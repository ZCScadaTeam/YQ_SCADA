using DiskSortMachine.APP.Config;
using DiskSortMachine.APP.Models;
using DiskSortMachine.APP.Serives.MES;
using DiskSortMachine.APP.Services.Communication;
using INET.Tools;
using System.Collections.Generic;
using System.Linq;
using DiskSortMachine.APP.Services.MES;
using ZC;
using ZC.IOC;

namespace DiskSortMachine.APP.Services.Business;

/// <summary>
/// 自动收包机PLC MES打印服务
/// 对应老程序的PLC请求()方法
/// 包含德利捷拍照功能
/// </summary>
public class AutoPlcMesPrintService : OpStationServiceBase
{
    private readonly AppLogger _logger;
    private readonly AutoPlcService _autoPlcService;
    private readonly ScannerService _scannerService;
    private readonly MesPrintService _mesPrintService;
    private readonly AutoPackageAppConfig _config;
    
    private bool _isProcessing = false;
    private DateTime _lastProcessTime = DateTime.MinValue;
    private const int MIN_PROCESS_INTERVAL_MS = 1000;
    
    // 条码ID队列（用于去重）
    private readonly Queue<string> _barcodeIdQueue = new Queue<string>();
    private readonly object _barcodeLock = new object();
    private const int MAX_QUEUE_SIZE = 120;
    
    // 事件：用于通知UI更新
    public event EventHandler<PackageInfo>? PackageProcessed;
    public event EventHandler<ScanResult>? ScanCompleted;

    public AutoPlcMesPrintService(
        [Inject(Name = "@AutoPlcMesPrint")] AppLogger logger,
        AutoPlcService autoPlcService,
        ScannerService scannerService,
        MesPrintService mesPrintService,
        AutoPackageAppConfig config)
        : base(logger)
    {
        _logger = logger;
        _autoPlcService = autoPlcService;
        _scannerService = scannerService;
        _mesPrintService = mesPrintService;
        _config = config;
    }

    protected override async Task Main(CancellationTokenSource cts)
    {
        _logger.Info("自动收包机PLC MES打印服务启动");

        while (!cts.IsCancellationRequested)
        {
            try
            {
                // 等待PLC服务就绪
                if (!_autoPlcService.IsConnected)
                {
                    await Task.Delay(1000, cts.Token);
                    continue;
                }

                // 处理MES打印请求
                await ProcessMesPrintRequest(cts.Token);

                await Task.Delay(500, cts.Token);
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "自动收包机PLC MES打印服务异常");
                await Task.Delay(1000, cts.Token);
            }
        }

        _logger.Info("自动收包机PLC MES打印服务停止");
    }

    /// <summary>
    /// 处理MES打印请求 - 对应老程序PLC请求()
    /// 触发：DB1001.528 = 1
    /// 读取：DB1001.536（数据字符串）
    /// 功能：MES打印 + 德利捷拍照
    /// 响应：DB1001.1316 = 1（成功）或 2（失败）
    ///       DB1001.1324（拍照结果条码）
    /// </summary>
    private async Task ProcessMesPrintRequest(CancellationToken ct)
    {
        try
        {
            // 防抖：检查处理间隔
            if ((DateTime.Now - _lastProcessTime).TotalMilliseconds < MIN_PROCESS_INTERVAL_MS)
            {
                return;
            }

            // 读取DB1001.528标志位
            var flagValue = await _autoPlcService.ReadInt32Async("DB1001.528", ct);
            if (flagValue != 1)
            {
                return;
            }

            // 检查是否正在处理
            if (_isProcessing)
            {
                _logger.Warn("已有处理中的MES打印请求");
                return;
            }

            _isProcessing = true;
            _lastProcessTime = DateTime.Now;

            _logger.Info("PLC发送MES打印请求码1");

            // 清除标志位
            await _autoPlcService.WriteInt32Async("DB1001.528", 0, ct);
            _logger.Info("DB1001.528 MES打印标志位置零成功");

            // 验证标志位已清除
            var verifyFlag = await _autoPlcService.ReadInt32Async("DB1001.528", ct);
            if (verifyFlag != 0)
            {
                _logger.Warn("警告：标志位置零后验证失败，可能被重新置位");
                return;
            }

            // 读取PLC发送的数据字符串（DB1001.536）
            var plcDataString = await _autoPlcService.ReadStringAsync("DB1001.536", 254, ct);
            _logger.Info($"读取PLC地址:DB1001.536数据：{plcDataString}");

            // 执行打印流程（核心逻辑）
            await ExecutePrintFlowAsync(plcDataString, ct);
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "处理MES打印请求异常");
        }
        finally
        {
            _isProcessing = false;
        }
    }

    /// <summary>
    /// 执行打印流程（核心逻辑）
    /// 可被自动打印和手动打印共享
    /// </summary>
    /// <param name="plcDataString">PLC数据字符串</param>
    /// <param name="ct">取消令牌</param>
    /// <param name="isManualTrigger">是否为手动触发（手动触发时跳过重复ID卡控）</param>
    public async Task ExecutePrintFlowAsync(string plcDataString, CancellationToken ct = default, bool isManualTrigger = false)
    {
        try
        {
            // 解析并上传MES（传递手动触发标志）
            var packageInfo = await ProcessMesData(plcDataString, ct, isManualTrigger);

            // 触发包裹处理完成事件
            if (packageInfo != null)
            {
                PackageProcessed?.Invoke(this, packageInfo);
            }

            // 等待2秒
            await Task.Delay(2000, ct);

            // 执行德利捷拍照
            var scanResult = await ExecuteCaptureAsync(ct);
            _logger.Info($"首次拍照结果：{scanResult}");

            // 检查拍照结果
            if (!scanResult.Contains("NG", StringComparison.OrdinalIgnoreCase))
            {
                // 拍照成功
                await HandleCaptureSuccess(scanResult, plcDataString, ct);
                
                // 触发扫码成功事件
                ScanCompleted?.Invoke(this, new ScanResult
                {
                    Success = true,
                    Data = scanResult,
                    Timestamp = DateTime.Now
                });
            }
            else
            {
                // 拍照失败，启动重拍机制
                _logger.Info("首次结果为NG，启动重拍机制...");
                var retrySuccess = await RetryCapture(plcDataString, ct);
                
                if (!retrySuccess)
                {
                    // 重拍失败
                    await HandleCaptureFailure(plcDataString, ct);
                    
                    // 触发扫码失败事件
                    ScanCompleted?.Invoke(this, new ScanResult
                    {
                        Success = false,
                        ErrorMessage = "扫码失败（三次重拍均失败）",
                        Timestamp = DateTime.Now
                    });
                }
            }
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "执行打印流程异常");
            throw; // 重新抛出异常，让调用方处理
        }
    }

    /// <summary>
    /// 处理MES数据（解析并上传）
    /// </summary>
    /// <param name="rawData">原始数据</param>
    /// <param name="ct">取消令牌</param>
    /// <param name="isManualTrigger">是否为手动触发（手动触发时跳过重复ID卡控）</param>
    private async Task<PackageInfo?> ProcessMesData(string rawData, CancellationToken ct, bool isManualTrigger = false)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(rawData))
            {
                _logger.Warn("原始数据为空，无需上传MES");
                return null;
            }

            // 解析数据：格式为 "挡位号,数量,设备ID,线别,侧边"
            var dataItems = rawData.Split(new char[] { ',' }, StringSplitOptions.RemoveEmptyEntries);
            if (dataItems.Length < 5)
            {
                _logger.Warn($"数据项不足（需5项，实际{dataItems.Length}项）：{string.Join(",", dataItems)}");
                return null;
            }

            var deviceId = dataItems[2].Trim();
            var line = dataItems[3].Trim();
            var side = dataItems[4].Trim();

            if (!byte.TryParse(dataItems[0].Trim(), out var gearNumber) ||
                !byte.TryParse(dataItems[1].Trim(), out var quantity))
            {
                _logger.Warn("第1/2项数据无法转换为byte类型，上传终止");
                return null;
            }

            // 检查唯一标识是否重复（手动触发时跳过此检查）
            if (!isManualTrigger)
            {
                var uniqueId = $"{deviceId}{line}{side}";
                bool isDuplicate = false;
                
                lock (_barcodeLock)
                {
                    isDuplicate = _barcodeIdQueue.Contains(uniqueId);
                    if (!isDuplicate)
                    {
                        if (_barcodeIdQueue.Count >= MAX_QUEUE_SIZE)
                        {
                            _barcodeIdQueue.Dequeue();
                        }
                        _barcodeIdQueue.Enqueue(uniqueId);
                        _logger.Info($"已添加最新唯一标识到队列: {uniqueId}");
                    }
                }

                if (isDuplicate)
                {
                    _logger.Warn($"检测到唯一标识重复: {uniqueId}，跳过MES上传");
                    return null;
                }
            }
            else
            {
                _logger.Info("手动触发模式，跳过重复ID卡控检查");
            }

            // 调用MES打印接口
            var packageInfo = new PackageInfo
            {
                BinNumber = gearNumber,
                Barcode = deviceId,
                Quantity = quantity,
                PipelineName = line,
                SideCode = side,
                Timestamp = DateTime.Now
            };
            var result = await _mesPrintService.SendPrintRequestAsync(packageInfo, ct);

            if (result.IsOk())
            {
                _logger.Info("MES打印请求成功");
                // 写入DB1001.532通知PLC MES请求成功
                await _autoPlcService.WriteInt32Async("DB1001.532", 1, ct);
                _logger.Info("MES返回OK，告知PLC MES请求成功");
            }
            else
            {
                _logger.Error($"MES打印请求失败: {result.Message}");
                await _autoPlcService.WriteInt32Async("DB1001.532", 2, ct);
                _logger.Info("告知PLC请求MES失败");
            }
            
            return packageInfo;
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "处理MES数据异常");
            return null;
        }
    }

    /// <summary>
    /// 执行德利捷拍照
    /// </summary>
    private async Task<string> ExecuteCaptureAsync(CancellationToken ct)
    {
        try
        {
            return await _scannerService.TriggerScanAsync(ct);
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "德利捷拍照异常");
            return "NG";
        }
    }

    /// <summary>
    /// 重拍机制（最多3次）
    /// </summary>
    private async Task<bool> RetryCapture(string plcDataString, CancellationToken ct)
    {
        for (int attempt = 1; attempt <= 3; attempt++)
        {
            try
            {
                _logger.Info($"重拍准备：第{attempt}次，等待500ms...");
                await Task.Delay(500, ct);

                var result = await ExecuteCaptureAsync(ct);
                _logger.Info($"第{attempt}次重拍结果：{result}");

                if (!result.Contains("NG", StringComparison.OrdinalIgnoreCase))
                {
                    // 重拍成功
                    await HandleCaptureSuccess(result, plcDataString, ct);
                    _logger.Info($"第{attempt}次重拍成功！停止重拍");
                    
                    // 触发扫码成功事件
                    ScanCompleted?.Invoke(this, new ScanResult
                    {
                        Success = true,
                        Data = result,
                        Timestamp = DateTime.Now
                    });
                    
                    return true;
                }
            }
            catch (Exception ex)
            {
                _logger.Error(ex, $"重拍异常（第{attempt}次）");
            }
        }

        _logger.Warn("三次重拍均失败，结果仍为NG");
        return false;
    }

    /// <summary>
    /// 处理拍照成功
    /// </summary>
    private async Task HandleCaptureSuccess(string scanResult, string plcDataString, CancellationToken ct)
    {
        try
        {
            // 写入成功标志
            await _autoPlcService.WriteInt32Async("DB1001.1316", 1, ct);
            _logger.Info("德利捷拍照成功");

            // 写入条码结果
            await _autoPlcService.WriteStringAsync("DB1001.1324", scanResult, ct);
            _logger.Info($"拍照成功发送PLC条码ID: {scanResult}");

            // 上传MES打印成功结果
            await SendMesPrintResult(plcDataString, true, ct);
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "处理拍照成功异常");
        }
    }

    /// <summary>
    /// 处理拍照失败
    /// </summary>
    private async Task HandleCaptureFailure(string plcDataString, CancellationToken ct)
    {
        try
        {
            // 写入失败标志
            await _autoPlcService.WriteInt32Async("DB1001.1316", 2, ct);
            _logger.Warn("德利捷采集失败");

            // 上传MES打印失败结果
            await SendMesPrintResult(plcDataString, false, ct);
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "处理拍照失败异常");
        }
    }

    /// <summary>
    /// 发送MES打印结果
    /// </summary>
    private async Task SendMesPrintResult(string rawData, bool success, CancellationToken ct)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(rawData))
            {
                return;
            }

            var dataItems = rawData.Split(new char[] { ',' }, StringSplitOptions.RemoveEmptyEntries);
            if (dataItems.Length < 5)
            {
                return;
            }

            var deviceId = dataItems[2].Trim();
            var line = dataItems[3].Trim();
            var side = dataItems[4].Trim();

            var packageInfo = new PackageInfo
            {
                Barcode = deviceId,
                PipelineName = line,
                SideCode = side,
                Timestamp = DateTime.Now
            };

            if (success)
            {
                await _mesPrintService.SendPrintSuccessAsync(packageInfo, ct);
                _logger.Info("打印成功接口MES上传成功");
            }
            else
            {
                await _mesPrintService.SendPrintFailureAsync(packageInfo, ct);
                _logger.Info("打印失败接口MES上传成功");
            }
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "发送MES打印结果异常");
        }
    }
}
