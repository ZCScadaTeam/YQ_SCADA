using System.Net.Sockets;
using AppZC.MgnDu.Core.Models.Cfg;
using CommunityToolkit.Mvvm.ComponentModel;
using HslCommunication.ModBus;
using HslCommunication.Profinet.Omron;
using INET.Tools;
using ZC.IOC;
using ZC.TaskService;

namespace DiskSortMachine.APP.Serives;

[ObservableObject]
public abstract partial class PlcServiceUdpBase : MainTaskService
{
	protected readonly AppLogger Logger;
	public PlcUdpClient Plc;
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
		Plc = new PlcUdpClient()
		{
			IpAddress = op060AppConfig.PlcAddress,
			Port = op060AppConfig.PlcPort,
			ReceiveTimeout = op060AppConfig.PlcReceiveTimeout,
			SA1 = 213,
		};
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

public class PlcUdpClient : OmronFinsUdp
{
	public Socket Socket => CoreSocket;
}

[ObservableObject]
public abstract partial class PlcServiceTcpBase : MainTaskService
{
	protected readonly AppLogger Logger;
	public PlcTcpClient Plc;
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
		Plc = new PlcTcpClient()
		{
			IpAddress = appConfig.PlcAddress,
			Port = appConfig.PlcPort,
			Station = appConfig.StationNum,
			ReceiveTimeOut = appConfig.PlcReceiveTimeout,
		};
	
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

public class PlcTcpClient : ModbusTcpNet
{
	public bool IsConnected => Socket!=null && Socket.Connected;
	public PlcTcpClient( ) : base()
	{
	}

	

	public Socket Socket => CoreSocket;
}