using AppZC.MgnDu.Core.Models;
using ZC.Config;

namespace DiskSortMachine.APP.Models;

public class Formula : ConfigBase
{
	public string Name { get; set; } = null!;
	public int ID { get; set; }
	
	public short PlcPartNo { get; set; }
	
	public List<string> PnList { get; set; }
	
	/// <summary>
	/// 工艺参数配方
	/// </summary>
	public WorkRecipe WorkFormula { get; set; } = null!;
	
	/// <summary>
	/// 子盘打印配方
	/// </summary>
	public PrintRecipe SubPrintFormula { get; set; } = null!;
	
	/// <summary>
	/// 母盘打印配方
	/// </summary>
	public PrintRecipe MasterPrintFormula { get; set; } = null!;
}