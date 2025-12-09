using DiskSortMachine.APP.Config;
using DiskSortMachine.APP.Models;
using DiskSortMachine.APP.Services;
using INET.Tools;
using ZC;
using ZC.IOC;

namespace DiskSortMachine.APP.Services.Communication;

/// <summary>
/// 扫码器服务（德利捷）
/// </summary>
public class ScannerService : OpStationServiceBase
{
    private readonly DatalogicScannerHelper _scanner;
    private readonly AutoPackageAppConfig _appConfig;
    
    /// <summary>
    /// 是否已连接
    /// </summary>
    public bool IsConnected => _scanner.IsConnected;
    
    /// <summary>
    /// 连接状态变化事件
    /// </summary>
    public event EventHandler<bool>? ConnectionStateChanged;
    
    public ScannerService(
        [Inject(Name = "@Scanner")] AppLogger logger,
        AutoPackageAppConfig appConfig) 
        : base(logger)
    {
        _appConfig = appConfig;
        
        // 初始化扫码器助手
        _scanner = new DatalogicScannerHelper(
            appConfig.Scanner.IpAddress, 
            appConfig.Scanner.Port,
            logger);
        
        // 订阅连接状态变化
        _scanner.ConnectionStateChanged += (s, connected) =>
        {
            Logger.Info($"扫码器连接状态: {(connected ? "已连接" : "已断开")}");
            ConnectionStateChanged?.Invoke(this, connected);
        };
        
        // 订阅数据接收事件
        _scanner.DataReceived += (s, data) =>
        {
            Logger.Debug($"扫码器接收数据: {data}");
        };
        
        Logger.Info($"初始化扫码器: {appConfig.Scanner.IpAddress}:{appConfig.Scanner.Port}");
    }
    
    protected override async ValueTask<Result> OnInitialize(object? context = null, CancellationToken ctk = default)
    {
        // 尝试连接扫码器
        var connected = await _scanner.OpenAsync(ctk);
        
        if (connected)
        {
            Logger.Info("扫码器连接成功");
            return Result.OK;
        }
        
        Logger.Warn("扫码器连接失败，将在使用时自动重连");
        return Result.OK; // 不阻止服务启动
    }
    
    protected override async Task Main(CancellationTokenSource cts)
    {
        Logger.Info("扫码器服务启动");
        
        // 保持连接
        while (!cts.IsCancellationRequested)
        {
            try
            {
                // 检查连接状态
                if (!_scanner.IsConnected)
                {
                    Logger.Warn("扫码器连接断开，尝试重连...");
                    await _scanner.OpenAsync(cts.Token);
                }
                
                await Task.Delay(5000, cts.Token);
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "扫码器服务异常");
                await Task.Delay(1000, cts.Token);
            }
        }
        
        Logger.Info("扫码器服务停止");
    }
    
    protected async ValueTask<Result> OnDestroy(CancellationToken ctk = default)
    {
        // 关闭连接
        await _scanner.CloseAsync();
        _scanner.Dispose();
        
        Logger.Info("扫码器服务已销毁");
        return Result.OK;
    }
    
    /// <summary>
    /// 触发扫码
    /// </summary>
    public async Task<string> TriggerScanAsync(CancellationToken ct = default)
    {
        try
        {
            var result = await _scanner.TriggerAsync(_appConfig.Scanner.Timeout, ct);
            
            Logger.Debug($"扫码结果: {result}");
            
            return result;
        }
        catch (Exception ex)
        {
            Logger.Error(ex, "扫码异常");
            return "NG";
        }
    }
    
    /// <summary>
    /// 带重试的扫码
    /// </summary>
    public async Task<string> ScanWithRetryAsync(int retryCount, CancellationToken ct = default)
    {
        try
        {
            var result = await _scanner.TriggerWithRetryAsync(
                retryCount,
                _appConfig.Scanner.Timeout,
                _appConfig.Scanner.RetryDelay,
                ct);
            
            if (!result.Contains("NG", StringComparison.OrdinalIgnoreCase))
            {
                Logger.Info($"扫码成功: {result}");
            }
            else
            {
                Logger.Error($"扫码失败，已重试{retryCount}次");
            }
            
            return result;
        }
        catch (Exception ex)
        {
            Logger.Error(ex, "扫码异常");
            return "NG";
        }
    }
    
    /// <summary>
    /// 扫码（使用配置的重试次数）
    /// </summary>
    public async Task<ScanResult> ScanAsync(CancellationToken ct = default)
    {
        try
        {
            var data = await ScanWithRetryAsync(_appConfig.Scanner.RetryCount, ct);
            return ScanResult.CreateSuccess(data);
        }
        catch (Exception ex)
        {
            return ScanResult.CreateFailure(ex.Message);
        }
    }
    
    /// <summary>
    /// 获取连接信息
    /// </summary>
    public string GetConnectionInfo()
    {
        return _scanner.GetConnectionInfo();
    }
}
