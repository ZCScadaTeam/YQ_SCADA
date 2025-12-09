namespace DiskSortMachine.APP.Services.Base;

/// <summary>
/// 通用的PLC信号接口
/// </summary>
public interface IProcessSignal
{
	/// <summary>
	/// 获取信号数据
	/// </summary>
	/// <returns>信号数据数组</returns>
	bool[] GetSignals();
} 