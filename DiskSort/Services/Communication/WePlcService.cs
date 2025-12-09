using AppZC.MgnDu.Core.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using DiskSortMachine.APP.Config;
using DiskSortMachine.APP.Models.Plc;
using DiskSortMachine.APP.Services.Base;
using DiskSortMachine.APP.Services.Base.PlcClients;
using DiskSortMachine.APP.Views.Curves.CustomCtrl;
using HslCommunication;
using HslCommunication.Core;
using INET.Tools;
using ZC;
using ZC.IOC;

namespace DiskSortMachine.APP.Services.Communication;

/// <summary>
/// WE包装线PLC服务
/// </summary>
public partial class WePlcService : BasePlcService<WePlcDataStruct>
{
    private readonly AutoPackageAppConfig _appConfig;
    
    [ObservableProperty]
    private string? _statusText = "未连接";
    
    public WePlcDataStruct Data => PlcStruct;
    
    public override int HeadCount => 4;
    
    public override string ServiceName => "WE包装线PLC";
    
    public WePlcService(
        DeviceStateViewModel devStateViewModel,
        [Inject(Name = "@WePLC")] AppLogger logger,
        AutoPackageAppConfig appConfig) 
        : base(devStateViewModel, logger, appConfig)
    {
        _appConfig = appConfig;
    }
    
    protected override async ValueTask<Result> OnInitialize(object? context = null, CancellationToken ctk = default)
    {
        // 使用配置中的PLC地址
        var config = _appConfig.WePlc;
        
        // 使用工厂创建PLC客户端（支持多种PLC类型）
        Plc = PlcClientFactory.CreatePlcClient(
            config.PlcType,      // 从配置读取PLC类型：S1200, S1500, ModbusTcp等
            config.IpAddress,
            config.Port);
        
        // 配置通用参数
        Plc.ReceiveTimeOut = config.HeartbeatInterval;
        
        // 如果是西门子PLC，设置机架号和槽号
        if (Plc is SiemensPlcClient siemensClient)
        {
            /*siemensClient.Rack = 0;
            siemensClient.Slot = 1;*/
            Logger.Info($"初始化西门子PLC: {config.PlcType}, {config.IpAddress}:{config.Port}");
        }
        else
        {
            Logger.Info($"初始化PLC: {config.PlcType}, {config.IpAddress}:{config.Port}");
        }
        
        return await base.OnInitialize(context, ctk);
    }
    
    protected override async Task<OperateResult<byte[]>> ReadPlcData()
    {
        // 读取整个DB1000数据块
        var address = Data.DBAddrStr;
        var length = (ushort)Data.Length;
        
        return await Plc.ReadAsync(address, length);
    }
    
    protected override async Task ProcessPlcData(byte[] dataBytes)
    {
        // 解析数据到结构体（框架会自动处理）
        Data.Deserialize(dataBytes.AsSpan(0))
            .Unwrap($"WE包装线PLC数据解析失败!");
        
        // 数据已更新，业务逻辑由其他服务处理
        await Task.CompletedTask;
    }
    
    /// <summary>
    /// 读取Int16
    /// </summary>
    public async Task<short> ReadInt16Async(string address, CancellationToken ct = default)
    {
        var result = await Plc.ReadInt16Async(address);
        if (!result.IsSuccess)
        {
            Logger.Error($"读取Int16失败: {address}, {result.Message}");
            throw new Exception($"读取失败: {result.Message}");
        }
        return result.Content;
    }
    
    /// <summary>
    /// 写入Int16
    /// </summary>
    public async Task<bool> WriteInt16Async(string address, short value, CancellationToken ct = default)
    {
        var result = await Plc.WriteAsync(address, value);
        if (!result.IsSuccess)
        {
            Logger.Error($"写入Int16失败: {address}={value}, {result.Message}");
        }
        return result.IsSuccess;
    }
    
    /// <summary>
    /// 心跳任务
    /// </summary>
    public async Task StartHeartbeatAsync(CancellationToken ct)
    {
        while (!ct.IsCancellationRequested)
        {
            try
            {
                // 写入心跳信号
                await WriteInt16Async("DB1000.144", 1, ct);
                await Task.Delay(700, ct);
                
                await WriteInt16Async("DB1000.144", 0, ct);
                await Task.Delay(700, ct);
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "心跳异常");
                await Task.Delay(1000, ct);
            }
        }
    }
}
