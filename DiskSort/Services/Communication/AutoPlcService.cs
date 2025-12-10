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
    /// <param name="address">PLC地址</param>
    /// <param name="length">字符串最大长度（西门子PLC STRING类型，默认254）</param>
    /// <param name="ct">取消令牌</param>
    public async Task<string> ReadStringAsync(string address, ushort length = 254, CancellationToken ct = default)
    {
        var result = await Plc.ReadStringAsync(address, length);
        if (!result.IsSuccess)
        {
            Logger.Error($"读取字符串失败: {address}, {result.Message}");
            throw new Exception($"读取失败: {result.Message}");
        }
        
        var rawString = result.Content;
        var cleanedString = rawString;
        
        // 西门子PLC STRING格式：前2字节是长度信息（字节0=最大长度，字节1=当前长度）
        // HSL库的ReadString可能没有正确处理这2个字节，需要手动清理
        if (!string.IsNullOrEmpty(rawString) && rawString.Length >= 2)
        {
            // 检查前2个字符是否是非打印字符（ASCII < 32 或 > 126）
            // 西门子STRING的长度字节通常是高ASCII值（如254, 180等）
            var firstChar = rawString[0];
            var secondChar = rawString[1];
            
            // 只要前2个字符中有任何一个是非打印字符，就认为是长度信息需要去掉
            // 这是因为正常的CSV数据（如"73,180,..."）不应该以非打印字符开头
            if ((firstChar < 32 || firstChar > 126) || (secondChar < 32 || secondChar > 126))
            {
                // 前2个字符包含长度信息，需要去掉
                cleanedString = rawString.Substring(2);
                Logger.Debug($"字符串前缀清理: 原始长度={rawString.Length}, 前2字节=[{(int)firstChar},{(int)secondChar}]");
            }
        }
        
        // 清理末尾的特殊字符：空字符(\0)、空格、回车、换行、制表符等
        var finalString = cleanedString.TrimEnd('\0', ' ', '\r', '\n', '\t');
        
        if (finalString.Length != rawString.Length)
        {
            Logger.Debug($"字符串清理完成: 原始长度={rawString.Length}, 清理后长度={finalString.Length}, 结果=\"{finalString}\"");
        }
        else
        {
            Logger.Debug($"字符串无需清理: \"{finalString}\"");
        }
        
        return finalString;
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
    
    /// <summary>
    /// 心跳任务
    /// 对应老程序的Sta2()方法
    /// </summary>
    public async Task StartHeartbeatAsync(CancellationToken ct)
    {
        while (!ct.IsCancellationRequested)
        {
            try
            {
                // 写入心跳信号（自动收包机PLC心跳地址：DB1001.1320）
                await WriteInt32Async("DB1001.1320", 0, ct);
                await Task.Delay(500, ct);
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "心跳异常");
                await Task.Delay(500, ct);
            }
        }
    }
}
