using System.Text;
using AppZC.MgnDu.Core.Models;
using AppZC.MgnDu.Core.Services;
using AppZC.MgnDu.Core.Tools.TextTemplate;
using DiskSortMachine.APP.BartenderPrint;
using DiskSortMachine.APP.HttpDemo.response;
using DiskSortMachine.APP.Models;
using DiskSortMachine.APP.Views.Curves.CustomCtrl;
using INET.Tools;
using ZC;
using ZC.IOC;
using PrintRecipe = DiskSortMachine.APP.Models.PrintRecipe;

namespace DiskSortMachine.APP.Serives;

/// <summary>
/// 打印信息
/// </summary>
public class PrintInfo
{
	public string Barcode { get; set; } = string.Empty;
	public bool IsOK { get; set; }
	public string PrintOutput { get; set; } = string.Empty;
	public string Msg { get; set; } = string.Empty;
	public Dictionary<string, string> ParamsMap { get; set; } = new();
}

/// <summary>
/// 打印服务基类，包含公共的打印逻辑
/// </summary>
public abstract class BasePrintService : IDisposable
{
    protected readonly AppLogger _logger;
    protected readonly MarkPrintCodeGenerator _generator;
    
    /// <summary>
    /// 当前使用的打印配方
    /// </summary>
    public PrintRecipe? PrintFormula { get; set; }
    
    /// <summary>
    /// 打印机实例
    /// </summary>
    public PrinterApp Printer { get; set; }
    
    /// <summary>
    /// 是否需要打印
    /// </summary>
    public bool IsNeedPrint { get; set; }
    
    /// <summary>
    /// 生成的条码
    /// </summary>
    public string? Barcode { get; protected set; } = string.Empty;
    
    private readonly AppLogger _userLogger;
    
    protected BasePrintService(
        AppLogger logger,
        KeyValueStorage keyValueStorage,
        ModelSelectorViewModel modelSelectorViewModel,
        PrinterApp printer,
        AppLogger userLogger,
        PrintRecipe? defaultPrintRecipe)
    {
        _userLogger = userLogger;
        Printer = printer;
        _logger = logger;
        PrintFormula = defaultPrintRecipe;
        _generator = new MarkPrintCodeGenerator
        {
            KeyValueStorage = keyValueStorage
        };
        modelSelectorViewModel.ModelChanged += ModelSelectorViewModelOnModelChanged;
    }
    
    /// <summary>
    /// 从配方中获取打印模板（子类实现，返回不同的模板）
    /// </summary>
    protected abstract PrintRecipe? GetPrintFormulaFromModel(Formula formula);
    
    /// <summary>
    /// 获取服务名称（用于日志）
    /// </summary>
    protected abstract string GetServiceName();
    
    private void ModelSelectorViewModelOnModelChanged(Formula? formula)
    {
        try
        {
            if (Global.CurSystemConfig.IsPrintEnabled)
            {
                if (formula != null)
                {
                    Task.Run(() =>
                    {
                        try
                        {
                            PrintRecipe? printFormula = GetPrintFormulaFromModel(formula);
                            if (printFormula != null && Printer.Path != printFormula.BtwPath)
                            {
                                Printer.Path = printFormula.BtwPath;
                                Printer.OpenFormat();
                                _logger.Info($"切换{GetServiceName()}打印模版:{Printer.Path}");
                            }
                        }
                        catch (Exception e)
                        {
                            _logger.Error($"异步切换{GetServiceName()}打印模版异常:{e.Message}");
                        }
                    });
                }
            }
        }
        catch (Exception e)
        {
            _logger.Error($"自动切换打印模版异常:{e.Message}");
        }
    }
    
    /// <summary>
    /// 刷新模板
    /// </summary>
    public bool ReflashTemplate(string path)
    {
        Printer.Path = path;
        var stateEnum = Printer.OpenFormat();
        _logger.Info($"刷新{GetServiceName()}打印模版:{Printer.Path}");
        return stateEnum == PrintStateEnum.就绪;
    }
    
    /// <summary>
    /// 生成打印信息（公共逻辑）
    /// </summary>
    public PrintInfo GeneratePrintInfo(MasterDiskData? data = null)
    {
        PrintInfo printInfo = new PrintInfo();
        
        if (PrintFormula == null)
        {
            printInfo.Msg = "打印模版配方为空";
            return printInfo;
        }
        
        _generator.Formula = PrintFormula;
        _generator.Variables["分隔符"] = !string.IsNullOrEmpty(PrintFormula.分割符号) ? PrintFormula.分割符号 : " ";
        _generator.Variables["生产日期"] = DateTime.Now.ToString("yyyyMMdd");
        _generator.Variables["当前时间"] = DateTime.Now;

        if (data != null)
        {
            SetDataVariables(data);
        }

        // 初始化模板
        InitializeTemplates();

        StringBuilder sb = new StringBuilder();
        _generator.KeyValueStorage!.StartTransaction();
        try
        {
            var setResult = _generator.SetSerial();
            if (setResult.IsError())
            {
                _logger.Error("打码失败！原因={}", setResult.Message);
                printInfo.Msg = setResult.Message;
                return printInfo;
            }
         
            sb.AppendLine("生成打印内容:");
            foreach (PrintParameter printParameter in PrintFormula.Parameters)
            {
                if (printParameter.IsCharacterTemplate)
                {
                    var generateResult = _generator.Generate(printParameter.Key);
                    if (generateResult.IsError())
                    {
                        _logger.Error("打标NG! 码内容生成失败！ {}", generateResult);
                        _generator.KeyValueStorage.RollbackTransaction();
                        printInfo.Msg = $"码内容生成失败:{generateResult.Value}";
                        return printInfo;
                    }

                    if (printParameter.Key.Contains("SN"))
                    {
                        printInfo.Barcode = generateResult.Value;
                    }
                    _logger.Info("码内容生成={}", generateResult.Value);
                    string code = generateResult.Value;
                    printInfo.ParamsMap[printParameter.Key] = code;
                    sb.AppendLine($"[{printParameter.Key}]:{code}");
                }
                else
                {
                    printInfo.ParamsMap[printParameter.Key] = printParameter.Value;
                    sb.AppendLine($"[{printParameter.Key}]:{printParameter.Value}");
                }

                Result<string> res = _generator.UpdateSerialToDB();
                if (res.IsError())
                {
                    _logger.Info("更新序列号异常:{}", res.Message);
                    _generator.KeyValueStorage.RollbackTransaction();
                    printInfo.Msg = $"更新序列号异常:{res.Message}";
                    return printInfo;
                }
            }
            
            _generator.KeyValueStorage!.CommitTransaction();
        }
        catch (Exception ex)
        {
            _generator.KeyValueStorage.RollbackTransaction();
            _logger.Error(ex);
            printInfo.Msg = $"生成异常:{ex.Message}";
            return printInfo;
        }

        printInfo.PrintOutput = sb.ToString();
        printInfo.IsOK = true;
        return printInfo;
    }
    
    /// <summary>
    /// 设置数据变量（子类可以重写以添加特定变量）
    /// </summary>
    protected virtual void SetDataVariables(MasterDiskData data)
    {
        _generator.Variables["PN"] = data.PN;
        _generator.Variables["DC"] = data.DC;
        _generator.Variables["QTY"] = data.QTY;
        _generator.Variables["VC"] = data.VC;
        _generator.Variables["PO"] = data.Po;
        _generator.Variables["LotNo"] = data.LotNo;
        _generator.Variables["ID"] = data.CodeId;
        _generator.Variables["MSD"] = data.MSD;
        _generator.Variables["Type"] = data.Type;
        _generator.Variables["XQty"] = data.X_qTY;
        _generator.Variables["Cavity"] = data.Cavity;
        _generator.Variables["BIN"] = data.Bin;
        _generator.Variables["MPN"] = data.MPN;
    }
    
    /// <summary>
    /// 初始化模板
    /// </summary>
    protected void InitializeTemplates()
    {
        if (PrintFormula == null) return;
        
        _generator.Templates.Clear();
        foreach (PrintParameter parameter in PrintFormula.Parameters)
        {
            if (parameter.IsCharacterTemplate)
            {
                TextTemplate template = new TextTemplate();
                template.SetTemplateString(parameter.Value);
                _generator.Templates.Add(parameter.Key, template);
            }
        }
    }
    
    /// <summary>
    /// 确保打印模板已加载
    /// </summary>
    protected bool EnsureTemplateLoaded()
    {
        if (PrintFormula == null)
        {
            _logger.Error("打印模版配方为空!!!");
            return false;
        }
        
        if (Printer.Format == null)
        {
            if (string.IsNullOrEmpty(PrintFormula.BtwPath))
            {
                _logger.Error("打印模版为空...");
                return false;
            }
            Printer.Path = PrintFormula.BtwPath;
            var printStateEnum = Printer.OpenFormat();
            if (printStateEnum != PrintStateEnum.就绪)
            {
                _logger.Error("加载打印模版异常...");
                return false;
            }
        }
        else
        {
            if (Printer.Path != PrintFormula.BtwPath)
            {
                Printer.Path = PrintFormula.BtwPath;
                var printStateEnum = Printer.OpenFormat();
                if (printStateEnum != PrintStateEnum.就绪)
                {
                    _logger.Error("重新加载打印模版异常...");
                    return false;
                }
            }
        }
        
        return true;
    }
    
    /// <summary>
    /// 初始化生成器变量
    /// </summary>
    protected void InitializeGeneratorVariables()
    {
        if (PrintFormula == null) return;
        
        _generator.Formula = PrintFormula;
        _generator.Variables["分隔符"] = !string.IsNullOrEmpty(PrintFormula.分割符号) ? PrintFormula.分割符号 : " ";
        _generator.Variables["生产日期"] = DateTime.Now.ToString("yyyyMMdd");
        _generator.Variables["当前时间"] = DateTime.Now;
    }
    
    /// <summary>
    /// 执行打印（公共逻辑）
    /// </summary>
    public virtual bool Print()
    {
        if (Global.CurSystemConfig.IsPrintEnabled == false)
        {
            return false;
        }

        if (!EnsureTemplateLoaded())
        {
            return false;
        }

        _logger.Info("触发打标签");
        InitializeGeneratorVariables();
        InitializeTemplates();

        _generator.KeyValueStorage!.StartTransaction();
        try
        {
            var setResult = _generator.SetSerial();
            if (setResult.IsError())
            {
                _logger.Error("打码失败！原因={}", setResult.Message);
                return false;
            }
            
            foreach (PrintParameter printParameter in PrintFormula!.Parameters)
            {
                if (printParameter.IsCharacterTemplate)
                {
                    var generateResult = _generator.Generate(printParameter.Key);
                    if (generateResult.IsError())
                    {
                        _logger.Error("打标NG! 码内容生成失败！ {}", generateResult);
                        _generator.KeyValueStorage.RollbackTransaction();
                        return false;
                    }
                    _logger.Info("码内容生成={}", generateResult.Value);
                    string code = generateResult.Value;
                    Printer.ChangeParams(printParameter.Key, code);
                    if (printParameter.Key.Contains("SN"))
                    {
                        Barcode = generateResult.Value!;
                    }
                }
                else
                {
                    Printer.ChangeParams(printParameter.Key, printParameter.Value);
                }

                Result<string> res = _generator.UpdateSerialToDB();
                if (res.IsError())
                {
                    _logger.Info("更新序列号异常:{}", res.Message);
                    return false;
                }
            }
        
            bool result = Printer.Print(out var printResult);
            if (result == false)
            {
                _logger.Error("打码失败！码={},原因={}", Barcode, printResult);
                return false;
            }
            else
            {
                _logger.Info("打码成功！码={}", Barcode);
            }
            _generator.KeyValueStorage!.CommitTransaction();
            IsNeedPrint = false;
        }
        catch (Exception ex)
        {
            _generator.KeyValueStorage.RollbackTransaction();
            _logger.Error(ex);
            return false;
        }
        return true;
    }
    
    /// <summary>
    /// 通过MES数据打印（公共逻辑）
    /// </summary>
    public bool PrintByMes(PrintConfigDto data)
    {
        if (Global.CurSystemConfig.IsPrintEnabled == false)
        {
            return false;
        }

        if (!EnsureTemplateLoaded())
        {
            return false;
        }
        _userLogger.Debug($"{GetServiceName()}开始打标签");
        _logger.Debug($"{GetServiceName()}触发打标签");
        try
        {
            SetMesPrintParams(data);
            bool result = Printer.Print(out var printResult);
            if (result == false)
            {
                _userLogger.Error($"{GetServiceName()}打码失败,原因={printResult}");
                _logger.Error($"{GetServiceName()}打码失败,原因={printResult}");
                return false;
            }
            _userLogger.Debug($"{GetServiceName()}标签打印成功");
            _logger.Debug($"{GetServiceName()}标签打印成功");
        }
        catch (Exception e)
        {
            _logger.Error($"{GetServiceName()}打码失败！,原因={e.Message},\n异常堆栈:{e.StackTrace}");
            _userLogger.Error($"{GetServiceName()}打码失败！,原因={e.Message}");
            return false;
        }
        return true;
    }
    
    /// <summary>
    /// 设置MES打印参数（子类可以重写以添加特定参数）
    /// </summary>
    protected virtual void SetMesPrintParams(PrintConfigDto data)
    {
        Printer.ChangeParams("pn", data.PN);
        Printer.ChangeParams("spec1", data.Spec1);
        Printer.ChangeParams("datecode", data.DateCode);
        Printer.ChangeParams("expdatecode", data.ExpDateCode);
        Printer.ChangeParams("qty", data.Qty);
        Printer.ChangeParams("lotno", data.LotNo);
        Printer.ChangeParams("vc", data.VC);
        Printer.ChangeParams("lot", data.Lot);
        Printer.ChangeParams("reelno", data.ReelNo);
        Printer.ChangeParams("bincode", data.BinCode);
        Printer.ChangeParams("xout", data.Xout);
        Printer.ChangeParams("msd", data.MSD);
    }
    
    /// <summary>
    /// 通过数据打印（公共逻辑）
    /// </summary>
    protected bool PrintByDataInternal(Action setParamsAction, string logPrefix)
    {
        if (Global.CurSystemConfig.IsPrintEnabled == false)
        {
            return false;
        }

        if (!EnsureTemplateLoaded())
        {
            return false;
        }

        _logger.Debug($"触发{logPrefix}打印标签");
        try
        {
            setParamsAction();
            bool result = Printer.Print(out var printResult);
            if (result == false)
            {
                _logger.Error($"{logPrefix}打码失败,原因={printResult}");
                return false;
            }
            _logger.Debug($"{logPrefix}标签打印成功");
        }
        catch (Exception e)
        {
            _logger.Error($"{logPrefix}打码失败！,原因={e.Message},\n异常堆栈:{e.StackTrace}");
            return false;
        }
        return true;
    }
    
    public virtual void Dispose()
    {
        Printer?.Dispose();
    }
}

