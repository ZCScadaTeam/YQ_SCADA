using System.Net.Sockets;
using AppZC.MgnDu.Core.Models.Cfg;
using CommunityToolkit.Mvvm.ComponentModel;
using DiskSortMachine.APP.Services.Base;
using DiskSortMachine.APP.Services.Base.PlcClients;
using HslCommunication.ModBus;
using HslCommunication.Profinet.Omron;
using INET.Tools;
using ZC.IOC;
using ZC.TaskService;

namespace DiskSortMachine.APP.Services;

[ObservableObject]
public abstract partial class PlcServiceUdpBase : MainTaskService
{
	protected readonly AppLogger Logger;
	public IPlcClient Plc;
	protected TaskCompletionSource? InternalCycleTaskCompletionSource;
	public DateTime CycleStartTime { get; set; }
	public TimeSpan CycleTotalTime { get; set; }
	[ObservableProperty] private string? _statusText = "未连接";

	public int CycleId
	{
		get => field;
		protected set => field = value;
	}

	public TaskCompletionSource CycleTaskCompletionSource
	{
		get
		{
			if (InternalCycleTaskCompletionSource is { Task.IsCompleted: false })
				return InternalCycleTaskCompletionSource;
			InternalCycleTaskCompletionSource = null;
			lock (this)
			{
				InternalCycleTaskCompletionSource ??=
					new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
			}

			return InternalCycleTaskCompletionSource;
		}
	}

	public bool IsConnected
	{
		get => field;
		set
		{
			if (field != value)
			{
				if (value)
					Logger.Info("已连接");
				else
					Logger.Error("未连接");
			}

			field = value;
		}
	}

	public PlcServiceUdpBase(
		[Inject(Name = "@PLC")] AppLogger logger,
		[Inject] OPStationAppConfigBase op060AppConfig) : base(logger.Name)
	{
		Logger = logger;
		
		// 使用工厂创建PLC客户端，默认使用Omron UDP
		Plc = PlcClientFactory.CreatePlcClient(
			op060AppConfig.PlcType ?? "OmronFinsUdp",
			op060AppConfig.PlcAddress,
			op060AppConfig.PlcPort);
		
		Plc.ReceiveTimeOut = op060AppConfig.PlcReceiveTimeout;
	}

	public async Task WaitNextCycleAsync(int waitCount = 2, int checkInterval = 50)
	{
		var startCycleId = CycleId;
		while (Math.Abs(CycleId - startCycleId) < waitCount)
		{
			if (checkInterval <= 0)
			{
				var waitTask = CycleTaskCompletionSource.Task;
				await waitTask;
			}
			else
			{
				await Task.Delay(checkInterval);
			}
		}
	}
}

// 保留PlcUdpClient用于向后兼容，但标记为过时
[Obsolete("请使用IPlcClient和PlcClientFactory代替")]
public class PlcUdpClient : OmronFinsUdp
{
	public Socket Socket => CoreSocket;
}

[ObservableObject]
public abstract partial class PlcServiceTcpBase : MainTaskService
{
	protected readonly AppLogger Logger;
	public IPlcClient Plc;
	protected TaskCompletionSource? InternalCycleTaskCompletionSource;
	public DateTime CycleStartTime { get; set; }
	public TimeSpan CycleTotalTime { get; set; }

	public int CycleId { get; protected set; }
	
	[ObservableProperty] 
	private string? _statusText = "未连接";

	public TaskCompletionSource CycleTaskCompletionSource
	{
		get
		{
			if (InternalCycleTaskCompletionSource is { Task.IsCompleted: false })
				return InternalCycleTaskCompletionSource;
			InternalCycleTaskCompletionSource = null;
			lock (this)
			{
				InternalCycleTaskCompletionSource ??=
					new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
			}

			return InternalCycleTaskCompletionSource;
		}
	}

	public bool IsConnected
	{
		get => field;
		set
		{
			if (field != value)
			{
				if (value)
					Logger.Info("已连接");
				else
					Logger.Error("未连接");
			}

			field = value;
		}
	}

	public PlcServiceTcpBase(
		[Inject(Name = "@PLC")] AppLogger logger,
		[Inject] OPStationAppConfigBase appConfig) : base(logger.Name)
	{
		Logger = logger;
		
		// 使用工厂创建PLC客户端，默认使用Modbus TCP
		Plc = PlcClientFactory.CreatePlcClient(
			appConfig.PlcType ?? "ModbusTcp",
			appConfig.PlcAddress,
			appConfig.PlcPort);
		
		Plc.ReceiveTimeOut = appConfig.PlcReceiveTimeout;
		
		// 如果是Modbus类型，设置站号
		if (Plc is ModbusPlcClient modbusClient)
		{
			modbusClient.Station = appConfig.StationNum;
		}
	}
	
	/// <summary>
	/// 构造函数重载 - 支持直接传入IPlcClient实例
	/// </summary>
	protected PlcServiceTcpBase(
		AppLogger logger,
		IPlcClient plcClient,
		string serviceName) : base(serviceName)
	{
		Logger = logger;
		Plc = plcClient;
	}

	public async Task WaitNextCycleAsync(int waitCount = 2, int checkInterval = 50)
	{
		var startCycleId = CycleId;
		while (Math.Abs(CycleId - startCycleId) < waitCount)
		{
			if (checkInterval <= 0)
			{
				var waitTask = CycleTaskCompletionSource.Task;
				await waitTask;
			}
			else
			{
				await Task.Delay(checkInterval);
			}
		}

		int a = 0;
	}
}

// 保留PlcTcpClient用于向后兼容，但标记为过时
[Obsolete("请使用IPlcClient和PlcClientFactory代替")]
public class PlcTcpClient : ModbusTcpNet
{
	public bool IsConnected => Socket!=null && Socket.Connected;
	public PlcTcpClient( ) : base()
	{
	}

	public Socket Socket => CoreSocket;
}