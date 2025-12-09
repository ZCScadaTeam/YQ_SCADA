using System.Diagnostics;
using CommunityToolkit.Mvvm.ComponentModel;
using DiskSortMachine.APP.Config;
using DiskSortMachine.APP.Services.Base;
using DiskSortMachine.APP.Views;
using DiskSortMachine.APP.Views.Curves.CustomCtrl;
using INET.Tools;
using ZC.IOC;
using ZC.TaskService;
using PlcSignalViewModel = DiskSortMachine.APP.Views.PLCIO.PlcSignalViewModel;

namespace DiskSortMachine.APP.Services.MianService.Base;

/// <summary>
/// PLC IO服务抽象基类
/// </summary>
[ObservableObject]
public abstract partial class BasePlcIOService : MainTaskService
{
	protected readonly LogViewModel _logViewModel;
	protected readonly PlcSignalViewModel _plcSignalViewModel;
	protected readonly IBasePlcService _plcService;
	
	private readonly AppLogger _logger;
	
	protected BasePlcIOService(
		[Inject(Name = "@BasePlcIOService")] AppLogger logger,
		LogViewModel logViewModel,
		IBasePlcService plcService,
		PlcSignalViewModel plcSignalViewModel,
		AppConfig appConfig) : base(logger.Name)
	{
		_logger =logger;
		_plcService = plcService;
		_logViewModel = logViewModel;
		_plcSignalViewModel = plcSignalViewModel;
	}
	
	protected override async Task Main(CancellationTokenSource cts)
	{
		_logger.Debug($"启动Plc IO 监控 工作服务... 设备类型: {_plcService.ServiceName}");
		Stopwatch sw = Stopwatch.StartNew();
		
		while (cts.IsCancellationRequested == false)
		{
			await _plcService.WaitNextCycleAsync();
			
			// 由子类实现具体的PLC数据处理逻辑
			await ProcessPlcData();
			
			await Task.Delay(1000);
		}
	}
	
	/// <summary>
	/// 处理PLC数据的抽象方法，由子类实现
	/// </summary>
	protected abstract Task ProcessPlcData();
} 