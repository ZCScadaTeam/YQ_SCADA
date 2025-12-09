using AppZC.MgnDu.Core.Models.Plc;
using AppZC.MgnDu.Core.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using DiskSortMachine.APP.Config;
using DiskSortMachine.APP.Services.Base;
using DiskSortMachine.APP.Views.Curves.CustomCtrl;
using HslCommunication;
using INET.Tools;
using ZC;
using ZC.HttpServer;
using ZC.IOC;
using PlcDataStruct = DiskSortMachine.APP.Models.Plc.PlcDataStruct;

namespace DiskSortMachine.APP.Services;

public class PlcResultPointDada
{
	public bool ReadResult { get; set; }
	
	public string Message { get; set; }
	
	public float[] x { get; set; }
	public float[] y { get; set; }
	public PlcResultPointDada()
	{
		
	}
	public PlcResultPointDada(bool result,string message,float[] x, float[] y)
	{
	}
}

[HttpApiController("/plc")]
public partial class MainPlcService : BasePlcService<PlcDataStruct>
{
	private readonly AppConfig _appConfig;
	
	[ObservableProperty]
	private DeviceStateViewModel _deviceStateViewModel;
	
	[ObservableProperty] 
	private string? _statusText = "未连接";

	public PlcDataStruct Data => PlcStruct;
	public override int HeadCount => 4;
	public override string ServiceName => "分盘机PLC";

	public MainPlcService(
		DeviceStateViewModel devStateViewModel,
		[Inject(Name = "@PLC")] AppLogger logger,
		[Inject] AppConfig appConfig) : base(devStateViewModel, logger, appConfig)
	{
		_appConfig = appConfig;
		_deviceStateViewModel = devStateViewModel;
	}

	protected override async Task<OperateResult<byte[]>> ReadPlcData()
	{
		var blockProcessSignal = PLCAddrManager<PlcDataStruct>.GetStartAddr();
		return await Plc.ReadAsync(blockProcessSignal, (ushort)PlcDataStruct.StructSize);
	}

	protected override async Task ProcessPlcData(byte[] dataBytes)
	{
		var blockProcessSignal = PLCAddrManager<PlcDataStruct>.GetStartAddr();
		Data.Deserialize(dataBytes.AsSpan((0) * 2))
			.Unwrap($"ProcessSignal [{blockProcessSignal}] 数据解析失败!");
	}
}