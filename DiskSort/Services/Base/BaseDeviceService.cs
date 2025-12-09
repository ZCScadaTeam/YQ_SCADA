using AppZC.MgnDu.Core.Models.Plc;
using DiskSortMachine.APP.Config;
using DiskSortMachine.APP.Views.Curves.CustomCtrl;
using INET.Tools;
using ZC;
using ZC.IOC;

namespace DiskSortMachine.APP.Services.Base;

/// <summary>
/// 设备服务基类
/// </summary>
public abstract class BaseDeviceService : IDeviceService
{
	protected readonly IObjectContainer _ioc;
	protected readonly AppLogger _logger;
	protected readonly AppConfig _appConfig;
	
	/// <summary>
	/// PLC服务实例
	/// </summary>
	protected IBasePlcService? _plcService;
	
	public abstract string DeviceType { get; }
	public abstract int HeadCount { get; }
	
	protected BaseDeviceService(
		IObjectContainer ioc,
		[Inject(Name = "@PLC")] AppLogger logger,
		[Inject] AppConfig appConfig)
	{
		_ioc = ioc;
		_logger = logger;
		_appConfig = appConfig;
	}
	
	/// <summary>
	/// 获取PLC服务
	/// </summary>
	/// <typeparam name="T">PLC服务类型</typeparam>
	/// <returns>PLC服务实例</returns>
	protected T GetPlcService<T>() where T : class, IBasePlcService
	{
		try
		{
			var service = _ioc.Get<T>();
			_logger.Debug($"成功获取PLC服务: {typeof(T).Name}");
			return service;
		}
		catch (Exception ex)
		{
			_logger.Error(ex, $"获取PLC服务失败: {typeof(T).Name}");
			throw;
		}
	}
	
	/// <summary>
	/// 获取PLC数据
	/// </summary>
	/// <typeparam name="T">PLC数据结构类型</typeparam>
	/// <returns>PLC数据</returns>
	protected T GetPlcData<T>() where T : class
	{
		if (_plcService == null)
		{
			_plcService = _ioc.Get<IBasePlcService>();
		}
		return _plcService.PlcStruct as T ?? throw new InvalidOperationException($"无法获取PLC数据: {typeof(T).Name}");
	}
	
	public virtual async Task StartAsync()
	{
		_logger.Info($"启动{DeviceType}设备服务");
		// 子类实现具体启动逻辑
		await Task.CompletedTask;
	}
	
	public virtual async Task StopAsync()
	{
		_logger.Info($"停止{DeviceType}设备服务");
		// 子类实现具体停止逻辑
		await Task.CompletedTask;
	}
} 