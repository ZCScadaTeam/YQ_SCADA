using AppZC.MgnDu.Core.Models;
using AppZC.MgnDu.Core.Services;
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
/// 子盘打印服务
/// </summary>
public class SubPrintService : BasePrintService
{
	public SubPrintService(
		[Inject(Name = "@子盘打印服务")] AppLogger logger,
		KeyValueStorage keyValueStorage,
		ModelSelectorViewModel modelSelectorViewModel,
		[Inject(SpecialName = "子盘打印机")] PrinterApp printer,
		[Inject(Name = Global.UserLogName)] AppLogger userLogger
	) : base(logger, keyValueStorage, modelSelectorViewModel, printer, userLogger,Global.CurSubPrintRecipe)
	{
	}
	
	/// <summary>
	/// 从配方中获取子盘打印模板
	/// </summary>
	protected override PrintRecipe? GetPrintFormulaFromModel(Formula formula)
	{
		return formula.SubPrintFormula;
	}
	
	/// <summary>
	/// 获取服务名称
	/// </summary>
	protected override string GetServiceName()
	{
		return "子盘";
	}
	
	/// <summary>
	/// 清除条码
	/// </summary>
	public void ClearBarcode()
	{
		Barcode = "";
	}
	
	/// <summary>
	/// 获取序列号
	/// </summary>
	public string GetSerialNumber()
	{
		if (PrintFormula == null)
		{
			return "";
		}
		
		InitializeGeneratorVariables();
		try
		{
			_generator.KeyValueStorage!.StartTransaction();
			var setResult = _generator.SetSerial();
			if (setResult.IsError())
			{
				_logger.Error("打码失败！原因={}", setResult.Message);
				return "";
			}

			Result<string> res = _generator.UpdateSerialToDB();
			if (res.IsError())
			{
				_logger.Info($"更新序列号异常:{res.Message}");
				return "";
			}
			_generator.KeyValueStorage!.CommitTransaction();
			var result = _generator.Variables["序列号"]?.ToString();
			return result ?? "";
		}
		catch (Exception e)
		{
			Console.WriteLine(e);
			_generator.KeyValueStorage!.RollbackTransaction();
		}

		return "";
	}
	
	/// <summary>
	/// 获取CodeID
	/// </summary>
	public string GetCodeID(SubDiskData data)
	{
		string serial = GetSerialNumber();
		_logger.Info($"获取流水号:[{serial}]");
		if (string.IsNullOrEmpty(serial))
		{
			return "";
		}
		string result = $"{data.PN}{DateTime.Now:yyMMdd}{serial}";
		return result;
	}
	
	/// <summary>
	/// 重写Print方法，添加IsNeedPrint检查
	/// </summary>
	public override bool Print()
	{
		if (IsNeedPrint == false)
		{
			return false;
		}
		return base.Print();
	}
	
	/*/// <summary>
	/// 通过数据打印子盘
	/// </summary>
	public bool PrintByData(SubDiskData data)
	{
     	return	PrintByMes();
		/*return PrintByDataInternal(() =>
		{
			Printer.ChangeParams("S01", data.PN);
			Printer.ChangeParams("S02", data.DC);
			Printer.ChangeParams("S03", data.QTY.ToString());
			Printer.ChangeParams("S04", data.VC);
			Printer.ChangeParams("S05", data.Po);
			Printer.ChangeParams("S06", data.LotNo);
			Printer.ChangeParams("S07", data.CodeId);
			Printer.ChangeParams("S08", data.Type);
			Printer.ChangeParams("S09", data.Cavity);
			Printer.ChangeParams("S10", data.Bin);
			Printer.ChangeParams("S11", data.X_qTY.ToString());
			Printer.ChangeParams("S12", data.MSD);
		}, "子盘");#1#
	}*/
}
