using AppZC.OP110.Models.Cfg;
using DiskSortMachine.APP.Views.SystemConfig;
using DiskSortMachine.APP.Views.Curves.CustomCtrl;
using DiskSortMachine.APP.Serives.MianService.Base;
using INET.Tools;
using ZC;
using ZC.IOC;

namespace DiskSortMachine.APP.Serives.MianService;

/// <summary>
/// PLC IO服务工厂，根据设备模式动态创建对应的PLC IO服务
/// </summary>
public static class PlcIoServiceFactory
{
	/// <summary>
	/// 根据设备模式注册对应的PLC IO服务
	/// </summary>
	/// <param name="ioc">IOC容器</param>
	/// <param name="deviceMode">设备模式</param>
	public static void RegisterPlcIOService(this IObjectContainer ioc, DeviceMode deviceMode)
	{
		
	}
} 