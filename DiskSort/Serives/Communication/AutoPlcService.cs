using AppZC.MgnDu.Core.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using DiskSortMachine.APP.Config;
using DiskSortMachine.APP.Models.Plc;
using DiskSortMachine.APP.Serives.Base;
using DiskSortMachine.APP.Views.Curves.CustomCtrl;
using HslCommunication;
using HslCommunication.Profinet.Siemens;
using INET.Tools;
using ZC;
using ZC.IOC;

namespace DiskSortMachine.APP.Serives.Communication;

/// <summary>
/// 自动收包机PLC服务
/// </summary>
public partial class AutoPlcService : BasePlcService<AutoPlcDataStruct>
{
    private readonly AutoPackageAppConfig _appConfig;
    
    [ObservableProperty]
    private string? _statusText = "未连接";
    
    public AutoPlcDataStruct Data => PlcStruct;
    
    public override int HeadCount => 4;
    
    public override string ServiceName => "自动收包机PLC";
    
    public AutoPlcService(
        DeviceStateViewModel devStateViewModel,
        [Inject(Name = "@AutoPLC")] AppLogger logger,
        AutoPackageAppConfig appConfig) 
        : base(devStateViewModel, logger, appConfig)
    {
        _appConfig = appConfig;
    }
    
    protected override async ValueTask<Result> OnInitialize(object? context = null, CancellationToken ctk = default)
    {
        // 使用配置中的PLC地址
        var config = _appConfig.AutoPlc;
        
        // 创建PLC连接
        Plc = new SiemensS7Net(
            config.PlcType == "S1500" ? SiemensPLCS.S1500 : SiemensPLCS.S1200,
            config.IpAddress);
        
        Logger.Info($"初始化自动收包机PLC: {config.IpAddress}:{config.Port}");
        
        return await base.OnInitialize(context, ctk);
    }
    
    protected override async Task<OperateResult<byte[]>> ReadPlcData()
    {
        // 读取整个DB1001数据块
        var address = Data.DBAddrStr;
        var length = (ushort)Data.Length;
        
        return await Plc.ReadAsync(address, length);
    }
    
    protected override async Task ProcessPlcData(byte[] dataBytes)
    {
        // 解析数据到结构体（框架会自动处理）
        Data.Deserialize(dataBytes.AsSpan(0))
            .Unwrap($"自动收包机PLC数据解析失败!");
        
        // 数据已更新，业务逻辑由其他服务处理
        await Task.CompletedTask;
    }
    
    /// <summary>
    /// 读取Int32
    /// </summary>
    public async Task<int> ReadInt32Async(string address, CancellationToken ct = default)
    {
        var result = await Plc.ReadInt32Async(address);
        if (!result.IsSuccess)
        {
            Logger.Error($"读取Int32失败: {address}, {result.Message}");
            throw new Exception($"读取失败: {result.Message}");
        }
        return result.Content;
    }
    
    /// <summary>
    /// 读取字符串
    /// </summary>
    public async Task<string> ReadStringAsync(string address, CancellationToken ct = default)
    {
        var result = await Plc.ReadStringAsync(address);
        if (!result.IsSuccess)
        {
            Logger.Error($"读取字符串失败: {address}, {result.Message}");
            throw new Exception($"读取失败: {result.Message}");
        }
        return result.Content;
    }
    
    /// <summary>
    /// 写入Int32
    /// </summary>
    public async Task<bool> WriteInt32Async(string address, int value, CancellationToken ct = default)
    {
        var result = await Plc.WriteAsync(address, value);
        if (!result.IsSuccess)
        {
            Logger.Error($"写入Int32失败: {address}={value}, {result.Message}");
        }
        return result.IsSuccess;
    }
    
    /// <summary>
    /// 写入字符串
    /// </summary>
    public async Task<bool> WriteStringAsync(string address, string value, CancellationToken ct = default)
    {
        var result = await Plc.WriteAsync(address, value);
        if (!result.IsSuccess)
        {
            Logger.Error($"写入字符串失败: {address}={value}, {result.Message}");
        }
        return result.IsSuccess;
    }
}
