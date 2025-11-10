using AppZC.MgnDu.Core.Models;
using AppZC.MgnDu.Core.Services;
using DiskSortMachine.APP.BartenderPrint;
using DiskSortMachine.APP.HttpDemo.response;
using DiskSortMachine.APP.Models;
using DiskSortMachine.APP.Views.Curves.CustomCtrl;
using INET.Tools;
using ZC.IOC;
using PrintRecipe = DiskSortMachine.APP.Models.PrintRecipe;

namespace DiskSortMachine.APP.Serives;

/// <summary>
/// 母盘打印服务
/// </summary>
public class MasterPrintService : BasePrintService
{
	public MasterPrintService(
		[Inject(Name = "@母盘打印服务")] AppLogger logger,
		KeyValueStorage keyValueStorage,
		FormulaService<Formula> formulaService,
		ModelSelectorViewModel modelSelectorViewModel,
		[Inject(SpecialName = "母盘打印机")] PrinterApp printer,
		[Inject(Name = Global.UserLogName)] AppLogger userLogger
	) : base(logger, keyValueStorage, modelSelectorViewModel, printer, userLogger,Global.CurMasterPrintRecipe)
	{
	}
	
	/// <summary>
	/// 从配方中获取母盘打印模板
	/// </summary>
	protected override PrintRecipe? GetPrintFormulaFromModel(Formula formula)
	{
		return formula.MasterPrintFormula;
	}
	
	/// <summary>
	/// 获取服务名称
	/// </summary>
	protected override string GetServiceName()
	{
		return "母盘";
	}
	
	/// <summary>
	/// 通过数据打印母盘
	/// </summary>
	public bool PrintByData(MasterDiskData data)
	{
		if (IsNeedPrint == false)
		{
			return false;
		}

		return PrintByDataInternal(() =>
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
		}, "母盘");
	}
}
