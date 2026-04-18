using AppZC.MgnDu.Core.Models;
using AppZC.MgnDu.Core.Services;
using AppZC.MgnDu.Core.Tools.TextTemplate;
using CurveCollect.APP.BartenderPrint;
using CurveCollect.APP.Models;
using CurveCollect.APP.Views.Curves.CustomCtrl;
using DiskSortMachine.APP;
using DiskSortMachine.APP.Models;
using DiskSortMachine.APP.Services;
using DiskSortMachine.APP.Views.Curves.CustomCtrl;
using INET.Tools;
using ZC;
using ZC.IOC;
using PrintRecipe = CurveCollect.APP.Models.PrintRecipe;

namespace CurveCollect.APP.Serives;

public class PrintService : IDisposable
{
	
	public string LastPrintBarcode { get; set; }
	
	/// <summary>
	/// 打码内容
	/// </summary>
	public string CurBarcode { get; set; } = string.Empty;
	
	private readonly AppLogger _logger;
	private readonly MarkPrintCodeGenerator _generator;
	private ModelSelectorViewModel _modelSelectorViewModel;
	private readonly FormulaService<Formula> _formulaService;
	public PrintRecipe? PrintFormula { get; set; } = AppGlobal.CurPrintRecipe;
	public PrinterApp Printer { get; set; }
	public PrintService(
		[Inject(Name = "@PrintService")] AppLogger logger,
		MarkPrintCodeGenerator generator,
		PrinterApp printer,
		FormulaService<Formula> formulaService
		) 
	{
		Printer = printer;
		_logger = logger;
		_generator = generator;
	
		_formulaService = formulaService;
		_generator.Formula = PrintFormula;
	}

	public void SetModelSelector(ModelSelectorViewModel  modelSelectorViewModel)
	{
		_modelSelectorViewModel = modelSelectorViewModel;
	}


	public bool IsNeedPrint { get; set; }
	public string? Barcode { get; set; } =String.Empty;
	
	public bool ReflashTemplate(string path)
	{
		Printer.Path = path;
		var stateEnum = Printer.OpenFormat();
		if (stateEnum!=PrintStateEnum.就绪)
		{
			return false;
		}
		return true;
	}
	
	public static string GetShiftType(DateTime dateTime)
	{
		// 白班时间：08:00 到 20:00
		TimeSpan dayStart = new TimeSpan(8, 0, 0);
		TimeSpan dayEnd = new TimeSpan(20, 0, 0);
		TimeSpan currentTime = dateTime.TimeOfDay;

		if (currentTime >= dayStart && currentTime < dayEnd)
		{
			return "A"; // 白班
		}
		else
		{
			return "B"; // 夜班
		}
	}
	
	public bool ExecutePrint(PrintRecipe recipe, bool isReprint)
{
    if (recipe == null)
    {
        _logger.Error("打印模版配方为空!!!");
        return false;
    }

    if (!isReprint)
    {
    }

    if (!EnsurePrinterReady(recipe.BtwPath))
        return false;

    _logger.Info($"[{recipe.Name}] 触发打标签");
    _generator.Formula = recipe;
    // 每次打印前清空变量，避免沿用上一次缓存导致“首打失败、二次成功”的偶发状态
    _generator.Variables.Clear();
    // 使用工位3最近一次读取到的拉力值作为打印变量
    _generator.Variables["初拉力"] = AppGlobal.LastOp3InitialPull?.ToString("F2") ?? "0.00";
    _generator.Variables["末拉力"] = AppGlobal.LastOp3FinalPull?.ToString("F2") ?? "0.00";
    
    _generator.Variables["分隔符"] = string.IsNullOrEmpty(recipe.分割符号) ? " " : recipe.分割符号;
    _generator.Variables["生产日期"] = DateTime.Now.ToString("yyyyMMdd");
    _generator.Variables["yyyyMMdd"] = DateTime.Now.ToString("yyyyMMdd");
    _generator.Variables["yyyy/MM/dd"] = DateTime.Now.ToString("yyyy/MM/dd");
    _generator.Variables["yy/MM/dd"] = DateTime.Now.ToString("yy/MM/dd");
    _generator.Variables["当前时间"] = DateTime.Now;
    _generator.Variables["yy"] = DateTime.Now.ToString("yy");
    _generator.Variables["yyyy"] = DateTime.Now.ToString("yyyy");
    _generator.Variables["MM"] = DateTime.Now.ToString("MM");
    _generator.Variables["dd"] = DateTime.Now.ToString("dd");
    _generator.Variables["班次"] = GetShiftType(DateTime.Now);
    _generator.Variables["空格"] = " ";
    _generator.Variables["第几天"] = GetDayOfYear(DateTime.Now).ToString("000");
    _generator.Templates.Clear();
    foreach (var parameter in recipe.Parameters.Where(p => p.IsCharacterTemplate))
    {
        var template = new TextTemplate();
        template.SetTemplateString(parameter.Value);
        _generator.Templates.Add(parameter.Key, template);
    }

    _generator.KeyValueStorage!.StartTransaction();
    try
    {
        // 关键：先拿到序列号并注入 Variables["序列号"]，再解析字符模板
        // 否则模板里含 !序列号 时，首次打印会因变量缺失而解析失败
        var serialResult = _generator.GetSerial() ;
        if (serialResult.IsError())
        {
            _logger.Error("打码失败！原因={}", serialResult.Message);
            return false;
        }

        // 先解析所有字符模板，并把结果回填到 Variables，支持模板之间相互引用（如 SN 引用 S3/S4）
        var resolvedTemplateValues = ResolveTemplateValues(recipe);
        if (resolvedTemplateValues.IsError())
        {
            _logger.Error("打标NG! 字符模板解析失败: {}", resolvedTemplateValues.Message);
            _generator.KeyValueStorage.RollbackTransaction();
            return false;
        }

        foreach (var parameter in recipe.Parameters)
        {
            string code = parameter.Value;
            if (parameter.IsCharacterTemplate)
            {
                if (!resolvedTemplateValues.Value!.TryGetValue(parameter.Key, out code))
                {
                    _logger.Error("打标NG! 模板 {} 未解析到结果", parameter.Key);
                    _generator.KeyValueStorage.RollbackTransaction();
                    return false;
                }
            }

            Printer.ChangeParams(parameter.Key, code);
            if (parameter.Key.Contains("SN"))
            {
	            _logger.Info("生成SN:{}", code);
	            //code=CurveMainPageViewModel. RemoveInvisibleCharacters(code);
	            Barcode = code;
	            LastPrintBarcode = code;
            }
        }

        if (!Printer.Print(out var printResult))
        {
            _logger.Error("打码失败！码={},原因={}", Barcode, printResult);
            return false;
        }

        _logger.Info("打码成功！码={}", Barcode);
        if (!isReprint)
        {
	        _generator.SetSerial();//流水号++;
	        var updateResult = _generator.UpdateSerialToDB();
	        if (updateResult.IsError())
	        {
		        _logger.Info("更新序列号异常:{}", updateResult.Message);
		        return false;
	        }
            _generator.KeyValueStorage!.CommitTransaction();
            IsNeedPrint = false;
        }
    }
    catch (Exception ex)
    {
        _generator.KeyValueStorage.RollbackTransaction();
        _logger.Error(ex);
        return false;
    }
    return true;
}

	private Result<Dictionary<string, string>> ResolveTemplateValues(PrintRecipe recipe)
	{
		var templateKeys = recipe.Parameters
			.Where(p => p.IsCharacterTemplate)
			.Select(p => p.Key)
			.ToHashSet();
		var unresolved = new HashSet<string>(templateKeys);
		var resolved = new Dictionary<string, string>();
		var maxRounds = Math.Max(1, templateKeys.Count * 2);
		var lastErrByKey = new Dictionary<string, string>();

		for (var round = 1; round <= maxRounds && unresolved.Count > 0; round++)
		{
			var progressed = false;
			foreach (var key in unresolved.ToList())
			{
				var generateResult = _generator.Generate(key);
				if (generateResult.IsError())
				{
					lastErrByKey[key] = generateResult.Message ?? generateResult.Code.ToString();
					continue;
				}

				var innerResult = generateResult.Value;
				if (innerResult.IsError())
				{
					lastErrByKey[key] = innerResult.Message ?? innerResult.Code.ToString();
					continue;
				}

				var val = innerResult.Value ?? string.Empty;
				resolved[key] = val;
				_generator.Variables[key] = val; // 关键：模板结果回填，供其它模板继续引用
				unresolved.Remove(key);
				progressed = true;
				_logger.Info("模板变量解析 {}={}", key, val);
			}

			if (!progressed)
			{
				break;
			}
		}

		if (unresolved.Count > 0)
		{
			var details = string.Join("; ", unresolved.Select(k => $"{k}:{(lastErrByKey.TryGetValue(k, out var e) ? e : "解析失败")}"));
			return Result.Err($"存在无法解析的模板变量（可能循环引用或依赖缺失）: {details}");
		}

		return Result.Ok(resolved);
	}

	public void ChangeSerial(int serial)
	{
		
	}

	public bool Print(PrintRecipe printFormula)
	{
	    return	ExecutePrint(printFormula, isReprint: false);
	}
	
	public bool Print()
	{
		// ✅ 获取最新配方
		var latestFormula = GetLatestPrintFormula();
		if (latestFormula == null)
		{
			_logger.Error("无法获取最新打印配方");
			return false;
		}
		
		return ExecutePrint(latestFormula, isReprint: false);
	}

	public bool RePrint(PrintRecipe rePrintFormula) => ExecutePrint(rePrintFormula, isReprint: true);

	/// <summary>
	/// 获取最新的打印配方
	/// ✅ 确保总是使用最新保存的配方，而不是缓存的旧配方
	/// </summary>
	private PrintRecipe? GetLatestPrintFormula()
	{
		try
		{
			// ✅ 第1步：获取当前选中的配方名称
			var currentProductName = _modelSelectorViewModel.SelectedPrintRecipe?.Name;
			if (string.IsNullOrEmpty(currentProductName))
			{
				_logger.Warn("当前配方为空，使用缓存的PrintFormula");
				return PrintFormula;
			}

			// ✅ 第2步：从FormulaService获取最新配方
			var formulaResult = _formulaService.Get(currentProductName);
			if (formulaResult.IsError())
			{
				_logger.Warn("获取最新配方失败: {}, 使用缓存的PrintFormula", formulaResult.Message);
				return PrintFormula;
			}

			// ✅ 第3步：获取最新的PrintFormula
			var latestFormula = formulaResult.Value?.PrintFormula;
			if (latestFormula == null)
			{
				_logger.Warn("配方的PrintFormula为空，使用缓存的PrintFormula");
				return PrintFormula;
			}

			// ✅ 第4步：同步缓存的PrintFormula
			PrintFormula = latestFormula;
			_generator.Formula = latestFormula;

			_logger.Info("✅ 已获取最新打印配方: {}", latestFormula.Name);
			return latestFormula;
		}
		catch (Exception ex)
		{
			_logger.Error("获取最新打印配方异常: {}", ex.Message);
			_logger.Error(ex);
			return PrintFormula;
		}
	}

	
	private bool EnsurePrinterReady(string? btwPath)
	{
		if (string.IsNullOrEmpty(btwPath))
		{
			_logger.Error("打印模版路径为空...");
			return false;
		}

		if (Printer.Format == null || Printer.Path != btwPath)
		{
			Printer.Path = btwPath;
			var state = Printer.OpenFormat();
			if (state != PrintStateEnum.就绪)
			{
				_logger.Error("加载打印模版异常...");
				return false;
			}
		}
		return true;
	}

	
	public int GetDayOfYear(DateTime date)
	{
		return date.DayOfYear;
	}
	
	/// </summary>
	/// <param name="printFormula">打印配方</param>
	/// <returns>打印是否成功</returns>
	public bool PrintBarcode(PrintRecipe printFormula)
	{
		_logger.Info("打印码: {}", CurBarcode);
		return ExecutePrint(printFormula, isReprint: false);
	}

	public void Dispose()
	{
		Printer?.Dispose();
	}
}