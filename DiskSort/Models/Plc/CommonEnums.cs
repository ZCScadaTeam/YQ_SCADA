namespace AppZC.MgnDu.Core.Models.Plc;

public enum MachineMode : short
{
	初始值 = 0,
	手动 = 1,
	自动 = 2,
	运行 = 3, //【自动状态】
}

public enum MachineAlarm : short
{
	无报警 = 0,
	存在报警 = 1,
}
// 1为KO.2为NG.0为未做
public enum StationStepResult : short
{
	未做 =0,
	OK = 1,
	NG = 2,
}