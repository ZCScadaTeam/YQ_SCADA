namespace DiskSortMachine.APP.Services.Base;

/// <summary>
/// 设备服务接口
/// </summary>
public interface IDeviceService
{
	/// <summary>
	/// 设备类型
	/// </summary>
	string DeviceType { get; }
	
	/// <summary>
	/// 压头数量
	/// </summary>
	int HeadCount { get; }
	
	/// <summary>
	/// 启动设备服务
	/// </summary>
	Task StartAsync();
	
	/// <summary>
	/// 停止设备服务
	/// </summary>
	Task StopAsync();
} 