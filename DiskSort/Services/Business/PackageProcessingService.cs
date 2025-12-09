using DiskSortMachine.APP.Config;
using DiskSortMachine.APP.Models;
using INET.Tools;
using System.Collections.Concurrent;
using DiskSortMachine.APP.Services.Communication;
using DiskSortMachine.APP.Services.MES;
using ZC;
using ZC.IOC;

namespace DiskSortMachine.APP.Services.Business;

/// <summary>
/// 包裹处理服务
/// 对应原WinForm中的PLC请求()方法
/// </summary>
public class PackageProcessingService : OpStationServiceBase
{
    private readonly AutoPlcService _plcService;
    private readonly ScannerService _scannerService;
    private readonly MesPrintService _mesService;
    private readonly AutoPackageAppConfig _appConfig;
    
    private readonly ConcurrentQueue<string> _processedBarcodes = new();
    private readonly SemaphoreSlim _processSemaphore = new(1, 1);
    private DateTime _lastProcessTime = DateTime.MinValue;
    
    // 事件：用于通知UI更新
    public event EventHandler<PackageInfo>? PackageProcessed;
    public event EventHandler<ScanResult>? ScanCompleted;
    
    public PackageProcessingService(
        AutoPlcService plcService,
        ScannerService scannerService,
        MesPrintService mesService,
        AutoPackageAppConfig appConfig,
        [Inject(Name = "@PackageProcessing")] AppLogger logger) 
        : base(logger)
    {
        _plcService = plcService;
        _scannerService = scannerService;
        _mesService = mesService;
        _appConfig = appConfig;
    }
    
    protected override async Task Main(CancellationTokenSource cts)
    {
        Logger.Info("包裹处理服务启动");
        
        while (!cts.IsCancellationRequested)
        {
            try
            {
                await ProcessPrintRequestAsync(cts.Token);
                await Task.Delay(500, cts.Token);
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "包裹处理异常");
                await Task.Delay(1000, cts.Token);
            }
        }
        
        Logger.Info("包裹处理服务停止");
    }
    
    /// <summary>
    /// 处理打印请求
    /// 对应原代码的 PLC请求() 方法
    /// </summary>
    private async Task ProcessPrintRequestAsync(CancellationToken ct)
    {
        // 防抖：最小处理间隔
        if ((DateTime.Now - _lastProcessTime).TotalMilliseconds < _appConfig.Processing.MinProcessInterval)
        {
            return;
        }
        
        // 防止并发处理
        if (!await _processSemaphore.WaitAsync(0, ct))
        {
            Logger.Debug("已有处理中的请求，跳过本次");
            return;
        }
        
        try
        {
            // 1. 读取PLC请求标志 (DB1001.528)
            var requestFlag = await _plcService.ReadInt32Async("DB1001.528", ct);
            if (requestFlag != 1)
            {
                return;
            }
            
            _lastProcessTime = DateTime.Now;
            Logger.Info("收到PLC打印请求");
            
            // 2. 清除请求标志
            await _plcService.WriteInt32Async("DB1001.528", 0, ct);
            
            // 3. 验证标志位已清除
            var verifyFlag = await _plcService.ReadInt32Async("DB1001.528", ct);
            if (verifyFlag != 0)
            {
                Logger.Warn("警告：标志位置零后验证失败，可能被重新置位");
                return;
            }
            
            // 4. 读取数据 (DB1001.536)
            var rawData = await _plcService.ReadStringAsync("DB1001.536", ct);
            Logger.Info($"读取PLC数据: {rawData}");
            
            // 5. 解析数据
            var packageInfo = ParsePackageData(rawData);
            
            // 6. 去重检查
            if (IsDuplicate(packageInfo.GetUniqueId()))
            {
                Logger.Warn($"检测到重复数据: {packageInfo.GetUniqueId()}，跳过处理");
                return;
            }
            
            // 7. 上传MES
            var mesResult = await _mesService.SendPrintRequestAsync(packageInfo, ct);
            if (mesResult.IsOk())
            {
                // MES上传成功，写入标志 (DB1001.532 = 1)
                await _plcService.WriteInt32Async("DB1001.532", 1, ct);
                Logger.Info("MES上传成功");
            }
            else
            {
                // MES上传失败，写入标志 (DB1001.532 = 2)
                await _plcService.WriteInt32Async("DB1001.532", 2, ct);
                Logger.Error($"MES上传失败: {mesResult.Message}");
                return;
            }
            
            // 8. 等待2秒后扫码
            await Task.Delay(2000, ct);
            
            // 9. 扫码（带重试）
            var scanResult = await _scannerService.ScanAsync(ct);
            Logger.Info($"扫码结果: {(scanResult.Success ? scanResult.Data : scanResult.ErrorMessage)}");
            
            // 10. 处理扫码结果
            await HandleScanResultAsync(packageInfo, scanResult.Data ?? string.Empty, ct);
            
            // 触发事件通知UI
            PackageProcessed?.Invoke(this, packageInfo);
            ScanCompleted?.Invoke(this, scanResult);
        }
        finally
        {
            _processSemaphore.Release();
        }
    }
    
    /// <summary>
    /// 解析包裹数据
    /// </summary>
    private PackageInfo ParsePackageData(string rawData)
    {
        if (string.IsNullOrWhiteSpace(rawData))
        {
            throw new ArgumentException("原始数据为空");
        }
        
        var parts = rawData.Split(',', StringSplitOptions.RemoveEmptyEntries);
        
        if (parts.Length < 5)
        {
            throw new ArgumentException($"数据格式错误，需要5项，实际{parts.Length}项");
        }
        
        if (!byte.TryParse(parts[0].Trim(), out var binNumber))
        {
            throw new ArgumentException($"Bin号解析失败: {parts[0]}");
        }
        
        if (!byte.TryParse(parts[1].Trim(), out var quantity))
        {
            throw new ArgumentException($"数量解析失败: {parts[1]}");
        }
        
        return new PackageInfo
        {
            BinNumber = binNumber,
            Quantity = quantity,
            Barcode = parts[2].Trim(),
            PipelineName = parts[3].Trim(),
            SideCode = parts[4].Trim(),
            Timestamp = DateTime.Now
        };
    }
    
    /// <summary>
    /// 去重检查
    /// </summary>
    private bool IsDuplicate(string uniqueId)
    {
        if (_processedBarcodes.Contains(uniqueId))
        {
            return true;
        }
        
        _processedBarcodes.Enqueue(uniqueId);
        
        // 保持队列大小
        while (_processedBarcodes.Count > _appConfig.Processing.MaxQueueSize)
        {
            _processedBarcodes.TryDequeue(out _);
        }
        
        Logger.Debug($"添加唯一标识到队列: {uniqueId}");
        return false;
    }
    
    /// <summary>
    /// 处理扫码结果
    /// </summary>
    private async Task HandleScanResultAsync(PackageInfo package, string scanResult, CancellationToken ct)
    {
        bool isSuccess = !scanResult.Contains("NG", StringComparison.OrdinalIgnoreCase);
        
        if (isSuccess)
        {
            // 扫码成功
            // 写入响应标志 (DB1001.1316 = 1)
            await _plcService.WriteInt32Async("DB1001.1316", 1, ct);
            
            // 写入扫码结果 (DB1001.1324)
            await _plcService.WriteStringAsync("DB1001.1324", scanResult, ct);
            
            // 通知MES打印成功
            await _mesService.SendPrintSuccessAsync(package, ct);
            
            Logger.Info($"扫码成功，结果已发送到PLC: {scanResult}");
        }
        else
        {
            // 扫码失败
            // 写入响应标志 (DB1001.1316 = 2)
            await _plcService.WriteInt32Async("DB1001.1316", 2, ct);
            
            // 通知MES打印失败
            await _mesService.SendPrintFailureAsync(package, ct);
            
            Logger.Error("扫码失败");
        }
    }
    
    /// <summary>
    /// 清空条码队列
    /// </summary>
    public void ClearBarcodeQueue()
    {
        while (_processedBarcodes.TryDequeue(out _)) { }
        Logger.Info("已清空条码队列");
    }
    
    /// <summary>
    /// 获取所有已处理的条码ID
    /// </summary>
    public List<string> GetAllBarcodeIds()
    {
        return _processedBarcodes.ToList();
    }
}
