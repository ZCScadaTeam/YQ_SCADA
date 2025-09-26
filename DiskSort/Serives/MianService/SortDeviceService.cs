using System.Collections.ObjectModel;
using AppZC.MgnDu.Core.Models;
using AppZC.MgnDu.Core.Models.Plc;
using AppZC.MgnDu.Core.Services;
using AppZC.OP110.Models.Cfg;
using CommunityToolkit.Mvvm.ComponentModel;
using DiskSortMachine.APP.Models;
using DiskSortMachine.APP.Models.Plc;
using DiskSortMachine.APP.UIInterface;
using DiskSortMachine.APP.Views.Curves.CustomCtrl;
using DiskSortMachine.APP.Serives.Base;
using DiskSortMachine.APP.ViewModels;
using DiskSortMachine.APP.Views;
using DiskSortMachine.APP.Views.Curves;
using DiskSortMachine.APP.Views.Curves.Model;
using DiskSortMachine.APP.Views.SystemConfig;
using HslCommunication;
using INET.Tools;
using SqlSugar;
using ZC.IOC;
using AA_Main_AutoTestViewModel = DiskSortMachine.APP.Views.AA_Main.AutoTestViewModel;
using AutoTestViewModel = DiskSortMachine.APP.Views.AA_Main.AutoTestViewModel;

namespace DiskSortMachine.APP.Serives;

/// <summary>
/// 四头服务
/// </summary>
[ObservableObject]
[RegisterToIOC(LifetimeType.Singleton)]
public partial class SortDeviceService : OpStationServiceBase
{
	public bool isCanWork { get; set; }
	
	private readonly ISqlSugarClient _dbClient;
	private readonly AppConfig _appConfig;
	
	private readonly LogViewModel  _logViewModel;
	
	
	private readonly ProductService _productService;
	
	private readonly SubPrintService _subPrintService;
	
	private readonly InputSelectorViewModel _inputSelectorViewModel;
	public required MainPlcService PlcService { get; init; }
	
	
	private readonly DeviceStateViewModel _deviceStateViewModel;
	
	[ObservableProperty]
	private ObservableCollection<MasterDiskData> masterDataList = new();
    
	[ObservableProperty]
	private ObservableCollection<SubDiskData> subDataList = new();

	private readonly AutoTestUiProxy _uiProxy;
	
	private  AA_Main_AutoTestViewModel? _autoTestViewModel;
	public PlcStateEnum PlcState { get; set; }
	public YieldViewModel YieldViewModel { get; init; }

	private readonly AppLogger _logger;


	public event Action OnSubFinished;
	
	public Formula CurFormula { get; set; }
	
	public void SetViewModel(AA_Main_AutoTestViewModel vm)
	{
		_autoTestViewModel = vm;
	}

	public SortDeviceService(
		[Inject(Name = "@SortDeviceService")] AppLogger logger,
		ISqlSugarClient dbClient,
		LogViewModel logViewModel,
		ModelSelectorViewModel modelSelectorViewModel,
		DeviceStateViewModel deviceStateViewModel,
		YieldViewModel yieldViewModel,
		ProductService productService,
		SubPrintService  subPrintService,
		InputSelectorViewModel inputSelectorViewModel,
		AppConfig appConfig) : base(logger)
	{
		_logger = logger;
		CurFormula = modelSelectorViewModel.Selectedformula;
		_deviceStateViewModel = deviceStateViewModel;
		_inputSelectorViewModel = inputSelectorViewModel;
		_subPrintService = subPrintService;
		YieldViewModel = yieldViewModel;
		_productService = productService;
	
		_dbClient = dbClient;
		_appConfig = appConfig;
		_logViewModel = logViewModel;
	}
	
	private static readonly Dictionary<PlcStateEnum, string> StateDescriptions = new()
	{
		{ PlcStateEnum.None, "未知状态" },
		{ PlcStateEnum.Waiting, "待机中" },
		{ PlcStateEnum.Running, "运行中" },
		{ PlcStateEnum.Warning, "报警" }
	};

	private void UpdateDeviceStatus(short stateValue)
	{
		if (Enum.IsDefined(typeof(PlcStateEnum), stateValue))
		{
			PlcStateEnum state = (PlcStateEnum)stateValue;
			PlcState =state;
			_deviceStateViewModel.DeviceStatus = StateDescriptions.GetValueOrDefault(state, "异常状态");
		}
		else
		{
			PlcState = PlcStateEnum.None;
			_deviceStateViewModel.DeviceStatus = "异常状态";
		}
	}
	
	
	protected override async Task Main(CancellationTokenSource cts)
	{
		var data = PlcService.Data;
		var plc = PlcService.Plc;
		short lastState = 0;
		_logger.Debug("SortDeviceService...");
		while (cts.IsCancellationRequested == false)
		{
			await PlcService.WaitNextCycleAsync();
		
			//PLC状态更新
			if (lastState != data.PlcState)
			{
				lastState = data.PlcState;
				UpdateDeviceStatus(lastState);
			}
			if (isCanWork==false)
			{
				await Task.Delay(200);
				continue;
			}
			
			if (data.SubFinishSignal==1)
			{
				_logger.Debug("收到PLC子盘作业完成信号...");
				//TODO 业务逻辑处理
				_subPrintService.IsNeedPrint = true;
				//_subPrintService.Print();
				//TODO 界面更新一条记录
				SubDiskData subData = new SubDiskData();
				subData.PN = "12345";
				//SubDataList.Add(subData);
				OnSubFinished?.Invoke();
				//_autoTestViewModel?.AddSubDataSafe(subData);
				OperateResult writeResult = await	plc.WriteAsync(PlcWriteAddr.SubFinish,(short)0);
				_logger.Debug($"复位PLC自盘作业完成信号:[{writeResult.IsSuccess}]...");
			}
			await Task.Delay(200);
		}
	}
	
	public static T[] SliceArray<T>(T[] source, int length)
	{
		if (source == null)
			throw new ArgumentNullException(nameof(source));
		if (length < 0)
			throw new ArgumentOutOfRangeException(nameof(length));

		int actualLength = Math.Min(length, source.Length);
		T[] result = new T[actualLength];
		Array.Copy(source, result, actualLength);
		return result;
	}

}