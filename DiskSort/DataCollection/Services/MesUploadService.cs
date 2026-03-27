using System.Net.Http.Json;
using System.Text.Json;
using System.Threading.Channels;
using DiskSortMachine.APP.DataCollection.Config;
using DiskSortMachine.APP.DataCollection.Models;
using DiskSortMachine.APP.Tools;
using INET.Tools;
using Scada.APP.DataCollection.Config;
using ZC.IOC;

namespace DiskSortMachine.APP.DataCollection.Services;

/// <summary>
/// MES上传服务
/// 使用Channel实现异步队列，支持指数退避重试
/// </summary>
public class MesUploadService : IDisposable
{
    private readonly Channel<AlarmUploadRequest> _alarmUploadQueue;
    private readonly Channel<StatusUploadRequest> _statusUploadQueue;
    private HttpClient _httpClient;
    private readonly DatabaseService _databaseService;
    private readonly MesConfig _mesConfig;
    private readonly AppLogger _logger;
    private readonly CancellationTokenSource _cts;
    private Task? _alarmProcessingTask;
    private Task? _statusProcessingTask;
    private bool _disposed;
    private readonly object _httpClientLock = new object();
    private readonly string _configFilePath;

    public MesUploadService(
        [Inject(Name = "MesUpload")] AppLogger logger,
        DatabaseService databaseService,
        MesConfig mesConfig)
    {
        _logger = logger;
        _databaseService = databaseService;
        _mesConfig = mesConfig;
        _cts = new CancellationTokenSource();

        // 获取配置文件路径
        _configFilePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, 
            "Assets", "Configs", "DataCollection", "MesConfig.json");

        // 创建报警上传队列
        _alarmUploadQueue = Channel.CreateUnbounded<AlarmUploadRequest>(new UnboundedChannelOptions
        {
            SingleReader = true,
            SingleWriter = false
        });

        // 创建状态上传队列
        _statusUploadQueue = Channel.CreateUnbounded<StatusUploadRequest>(new UnboundedChannelOptions
        {
            SingleReader = true,
            SingleWriter = false
        });

        // 配置HttpClient
        _httpClient = CreateHttpClient();

        _logger.Info($"MES上传服务初始化完成，当前环境: {_mesConfig.GetEnvironmentName()}");
        _logger.Info($"报警上传URL: {_mesConfig.GetAlarmUploadUrl()}");
        _logger.Info($"状态上传URL: {_mesConfig.GetStatusUploadUrl()}");
    }

    /// <summary>
    /// 创建HttpClient
    /// </summary>
    private HttpClient CreateHttpClient()
    {
        return new HttpClient
        {
            Timeout = TimeSpan.FromMilliseconds(_mesConfig.Timeout)
        };
    }

    /// <summary>
    /// 切换MES环境
    /// </summary>
    public async Task SwitchEnvironmentAsync(MesEnvironment environment)
    {
        lock (_httpClientLock)
        {
            _mesConfig.CurrentEnvironment = environment;
            
            // 重新创建HttpClient
            _httpClient?.Dispose();
            _httpClient = CreateHttpClient();

            _logger.Info($"MES环境已切换到: {_mesConfig.GetEnvironmentName()}");
            _logger.Info($"报警上传URL: {_mesConfig.GetAlarmUploadUrl()}");
            _logger.Info($"状态上传URL: {_mesConfig.GetStatusUploadUrl()}");
        }

        // 持久化保存到配置文件
        await SaveConfigToFileAsync();
    }

    /// <summary>
    /// 切换MES环境（同步版本，保持向后兼容）
    /// </summary>
    public void SwitchEnvironment(MesEnvironment environment)
    {
        _ = SwitchEnvironmentAsync(environment);
    }

    /// <summary>
    /// 保存配置到文件
    /// </summary>
    private async Task SaveConfigToFileAsync()
    {
        try
        {
            // 创建配置根对象
            var configRoot = new
            {
                MesConfig = new
                {
                    CurrentEnvironment = (int)_mesConfig.CurrentEnvironment,
                    _mesConfig.TestIp,
                    _mesConfig.ProductionIp,
                    _mesConfig.Port,
                    _mesConfig.AlarmUploadPath,
                    _mesConfig.StatusUploadPath,
                    _mesConfig.Timeout,
                    _mesConfig.MaxRetries,
                    _mesConfig.RetryDelayMs,
                    _mesConfig.MaxRetryDelayMs,
                    MaxConcurrentUploads = 5,
                    _mesConfig.Enabled
                }
            };

            // 序列化为JSON
            var options = new JsonSerializerOptions
            {
                WriteIndented = true,
                Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping
            };
            var jsonString = JsonSerializer.Serialize(configRoot, options);

            // 写入文件
            await File.WriteAllTextAsync(_configFilePath, jsonString);

            _logger.Info($"MES配置已保存到文件: {_configFilePath}");
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "保存MES配置到文件失败");
        }
    }

    /// <summary>
    /// 获取当前环境
    /// </summary>
    public MesEnvironment GetCurrentEnvironment()
    {
        return _mesConfig.CurrentEnvironment;
    }

    /// <summary>
    /// 获取当前环境名称
    /// </summary>
    public string GetCurrentEnvironmentName()
    {
        return _mesConfig.GetEnvironmentName();
    }

    /// <summary>
    /// 启动上传服务
    /// </summary>
    public void Start()
    {
        if (!_mesConfig.Enabled)
        {
            _logger.Warn("MES上传服务已禁用");
            return;
        }

        _logger.Info("启动MES上传服务");
        _alarmProcessingTask = Task.Run(() => ProcessAlarmUploadQueueAsync(_cts.Token));
        _statusProcessingTask = Task.Run(() => ProcessStatusUploadQueueAsync(_cts.Token));
    }

    /// <summary>
    /// 停止上传服务
    /// </summary>
    public async Task StopAsync()
    {
        _logger.Info("停止MES上传服务");
        
        _cts.Cancel();
        _alarmUploadQueue.Writer.Complete();
        _statusUploadQueue.Writer.Complete();

        var tasks = new List<Task>();
        if (_alarmProcessingTask != null) tasks.Add(_alarmProcessingTask);
        if (_statusProcessingTask != null) tasks.Add(_statusProcessingTask);

        if (tasks.Count > 0)
        {
            await Task.WhenAll(tasks);
        }

        _logger.Info("MES上传服务已停止");
    }

    /// <summary>
    /// 队列报警上传请求
    /// </summary>
    public void QueueUpload(AlarmUploadRequest request)
    {
        if (!_mesConfig.Enabled)
        {
            _logger.Debug($"MES上传已禁用，跳过报警: {request.AlarmCode}");
            return;
        }

        var success = _alarmUploadQueue.Writer.TryWrite(request);
        if (success)
        {
            _logger.Debug($"报警已加入上传队列: {request.AlarmCode}, PLC: {request.PlcName}");
        }
        else
        {
            _logger.Error($"报警加入上传队列失败: {request.AlarmCode}");
        }
    }

    /// <summary>
    /// 队列状态上传请求
    /// </summary>
    public void QueueStatusUpload(StatusUploadRequest request)
    {
        if (!_mesConfig.Enabled)
        {
            _logger.Debug($"MES上传已禁用，跳过状态: PLC {request.PlcName}");
            return;
        }

        var success = _statusUploadQueue.Writer.TryWrite(request);
        if (success)
        {
            _logger.Debug($"状态已加入上传队列: PLC={request.PlcName}, procId={request.ProcId}, eqptId={request.EqptId}, eqptStat={request.EqptStat}");
        }
        else
        {
            _logger.Error($"状态加入上传队列失败: PLC {request.PlcName}");
        }
    }

    /// <summary>
    /// 处理报警上传队列
    /// </summary>
    private async Task ProcessAlarmUploadQueueAsync(CancellationToken cancellationToken)
    {
        _logger.Info("MES报警上传队列处理线程启动");
        var processedCount = 0;

        try
        {
            await foreach (var request in _alarmUploadQueue.Reader.ReadAllAsync(cancellationToken))
            {
                try
                {
                    processedCount++;
                    _logger.Debug($"开始处理报警上传请求 #{processedCount}: {request.AlarmCode}");
                    await ProcessAlarmUploadRequestAsync(request, cancellationToken);
                }
                catch (Exception ex)
                {
                    _logger.Error(ex, $"处理报警上传请求失败: {request.AlarmCode}");
                }
            }
        }
        catch (OperationCanceledException)
        {
            _logger.Info($"MES报警上传队列处理线程收到取消信号，已处理 {processedCount} 个请求");
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "MES报警上传队列处理线程异常");
        }

        _logger.Info($"MES报警上传队列处理线程结束，共处理 {processedCount} 个请求");
    }

    /// <summary>
    /// 处理状态上传队列
    /// </summary>
    private async Task ProcessStatusUploadQueueAsync(CancellationToken cancellationToken)
    {
        _logger.Info("MES状态上传队列处理线程启动");
        var processedCount = 0;

        try
        {
            await foreach (var request in _statusUploadQueue.Reader.ReadAllAsync(cancellationToken))
            {
                try
                {
                    processedCount++;
                    _logger.Debug($"开始处理状态上传请求 #{processedCount}: PLC {request.PlcName}");
                    await ProcessStatusUploadRequestAsync(request, cancellationToken);
                }
                catch (Exception ex)
                {
                    _logger.Error(ex, $"处理状态上传请求失败: PLC {request.PlcName}");
                }
            }
        }
        catch (OperationCanceledException)
        {
            _logger.Info($"MES状态上传队列处理线程收到取消信号，已处理 {processedCount} 个请求");
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "MES状态上传队列处理线程异常");
        }

        _logger.Info($"MES状态上传队列处理线程结束，共处理 {processedCount} 个请求");
    }

    /// <summary>
    /// 处理单个报警上传请求（带重试）
    /// </summary>
    private async Task ProcessAlarmUploadRequestAsync(AlarmUploadRequest request, CancellationToken cancellationToken)
    {
        var success = false;
        var retryCount = 0;

        while (!success && retryCount <= _mesConfig.MaxRetries && !cancellationToken.IsCancellationRequested)
        {
            try
            {
                success = await UploadToMesAsync(request, cancellationToken);

                if (success)
                {
                    // 上传成功，更新数据库同步状态
                    await _databaseService.UpdateAlarmSyncStatusAsync(request.AlarmRecordId, true);
                    _logger.Info($"报警上传成功: {request.AlarmCode}, PLC: {request.PlcName}, " +
                               $"状态: {(request.IsActive ? "激活" : "解除")}");
                }
                else
                {
                    retryCount++;
                    if (retryCount <= _mesConfig.MaxRetries)
                    {
                        // 计算指数退避延迟
                        var delay = CalculateBackoffDelay(retryCount);
                        _logger.Warn($"报警上传失败，{delay}ms后重试 ({retryCount}/{_mesConfig.MaxRetries}): " +
                                   $"{request.AlarmCode}, PLC: {request.PlcName}");
                        await Task.Delay(delay, cancellationToken);
                    }
                    else
                    {
                        _logger.Error($"报警上传失败，已达最大重试次数 ({_mesConfig.MaxRetries}): " +
                                    $"{request.AlarmCode}, PLC: {request.PlcName}");
                    }
                }
            }
            catch (OperationCanceledException)
            {
                _logger.Info($"上传操作被取消: {request.AlarmCode}");
                throw;
            }
            catch (Exception ex)
            {
                retryCount++;
                _logger.Error(ex, $"上传报警时发生异常 ({retryCount}/{_mesConfig.MaxRetries}): " +
                                 $"{request.AlarmCode}, PLC: {request.PlcName}");

                if (retryCount <= _mesConfig.MaxRetries)
                {
                    var delay = CalculateBackoffDelay(retryCount);
                    await Task.Delay(delay, cancellationToken);
                }
            }
        }
    }

    /// <summary>
    /// 上传到MES
    /// </summary>
    private async Task<bool> UploadToMesAsync(AlarmUploadRequest request, CancellationToken cancellationToken)
    {
        try
        {
            // 构建MES请求
            // AlarmId 使用配置的AlarmId字段
            var mesRequest = new MesAlarmRequest
            {
                AlarmId = request.AlarmId, // 使用配置的AlarmId
                EqptId = request.DeviceId, // 使用配置的DeviceId
                Event = request.IsActive ? "1" : "0",
                EvtTime = request.Timestamp.ToString("yyyy-MM-dd HH:mm:ss")
            };

            // 包装为数组
            var requestArray = new[] { mesRequest };

            // 获取完整URL
            var fullUrl = _mesConfig.GetAlarmUploadUrl();

            _logger.Debug($"准备发送MES报警请求: AlarmId={mesRequest.AlarmId}, EqptId={mesRequest.EqptId}, " +
                         $"Event={mesRequest.Event}, EvtTime={mesRequest.EvtTime}, PLC={request.PlcName}, 描述={request.Description}");
            _logger.Debug($"请求URL: {fullUrl}");

            HttpClient client;
            lock (_httpClientLock)
            {
                client = _httpClient;
            }

            // 发送HTTP POST请求
            var response = await client.PostAsJsonAsync(
                fullUrl,
                requestArray,
                cancellationToken);

            // 先读取原始响应内容用于调试
            var responseContent = await response.Content.ReadAsStringAsync(cancellationToken);
            _logger.Debug($"设备报警接口MES响应状态码: {response.StatusCode}, 原始响应: {responseContent.Substring(0, Math.Min(500, responseContent.Length))}");

            // 检查响应状态
            if (!response.IsSuccessStatusCode)
            {
                _logger.Warn($"MES响应HTTP错误: {response.StatusCode}, 内容: {responseContent}");
                return false;
            }

            // 尝试解析JSON响应
            MesResponse? mesResponse = null;
            try
            {
                mesResponse = System.Text.Json.JsonSerializer.Deserialize<MesResponse>(responseContent);
            }
            catch (System.Text.Json.JsonException jsonEx)
            {
                _logger.Error(jsonEx, $"MES响应JSON解析失败，原始内容: {responseContent}");
                return false;
            }

            if (mesResponse != null && mesResponse.IsSuccess)
            {
                _logger.Info($"MES报警响应成功: Code={mesResponse.Code}, Message={mesResponse.Message}");
                return true;
            }
            else
            {
                var errorMsg = mesResponse?.Message ?? "未知错误";
                _logger.Warn($"MES报警响应失败: Code={mesResponse?.Code}, Message={errorMsg}");
                return false;
            }
        }
        catch (HttpRequestException ex)
        {
            _logger.Error(ex, $"HTTP请求失败: {request.Description}, 错误: {ex.Message}");
            return false;
        }
        catch (TaskCanceledException ex)
        {
            _logger.Warn($"HTTP请求超时: {request.Description}, 超时时间: {_mesConfig.Timeout}ms");
            return false;
        }
        catch (Exception ex)
        {
            _logger.Error(ex, $"上传到MES时发生异常: {request.Description}");
            _logger.Error($"上传mes异常{ex.Message} \n异常堆栈:{ex.StackTrace}");
            return false;
        }
    }

    /// <summary>
    /// 处理单个状态上传请求（带重试）
    /// </summary>
    private async Task ProcessStatusUploadRequestAsync(StatusUploadRequest request, CancellationToken cancellationToken)
    {
        var success = false;
        var retryCount = 0;

        while (!success && retryCount <= _mesConfig.MaxRetries && !cancellationToken.IsCancellationRequested)
        {
            try
            {
                success = await UploadStatusToMesAsync(request, cancellationToken);

                if (success)
                {
                    _logger.Info($"状态上传成功: PLC={request.PlcName}, procId={request.ProcId}, eqptId={request.EqptId}, eqptStat={request.EqptStat}");
                }
                else
                {
                    retryCount++;
                    if (retryCount <= _mesConfig.MaxRetries)
                    {
                        var delay = CalculateBackoffDelay(retryCount);
                        _logger.Warn($"状态上传失败，{delay}ms后重试 ({retryCount}/{_mesConfig.MaxRetries}): " +
                                   $"PLC {request.PlcName}");
                        await Task.Delay(delay, cancellationToken);
                    }
                    else
                    {
                        _logger.Error($"状态上传失败，已达最大重试次数 ({_mesConfig.MaxRetries}): " +
                                    $"PLC {request.PlcName}");
                    }
                }
            }
            catch (OperationCanceledException)
            {
                _logger.Info($"状态上传操作被取消: PLC {request.PlcName}");
                throw;
            }
            catch (Exception ex)
            {
                retryCount++;
                _logger.Error(ex, $"上传状态时发生异常 ({retryCount}/{_mesConfig.MaxRetries}): " +
                                 $"PLC {request.PlcName}");

                if (retryCount <= _mesConfig.MaxRetries)
                {
                    var delay = CalculateBackoffDelay(retryCount);
                    await Task.Delay(delay, cancellationToken);
                }
            }
        }
    }

    /// <summary>
    /// 上传状态到MES
    /// </summary>
    private async Task<bool> UploadStatusToMesAsync(StatusUploadRequest request, CancellationToken cancellationToken)
    {
        try
        {
            // 构建MES状态请求
            var mesRequest = new MesStatusRequest
            {
                ProcId = request.ProcId,
                EqptId = request.EqptId,
                EqptStat = request.EqptStat
            };

            // 获取完整URL
            var fullUrl = _mesConfig.GetStatusUploadUrl();

            _logger.Debug($"发送MES状态请求: procId={request.ProcId}, eqptId={request.EqptId}, eqptStat={request.EqptStat}, PLC={request.PlcName}");
            _logger.Debug($"请求URL: {fullUrl}");

            HttpClient client;
            lock (_httpClientLock)
            {
                client = _httpClient;
            }

            // 发送HTTP POST请求
            var response = await client.PostAsJsonAsync(
                fullUrl,
                mesRequest,
                cancellationToken);
            var responseContent = await response.Content.ReadAsStringAsync(cancellationToken);
            _logger.Debug($"设备状态接口Mes返回:HTTP状态码{response.StatusCode} ,\n内容:{responseContent}");
            // 读取响应
           var  mesResponse = System.Text.Json.JsonSerializer.Deserialize<MesStatusResponse>(responseContent);
            //var mesResponse = await response.Content.ReadFromJsonAsync<MesResponse>(cancellationToken: cancellationToken);

            if (response.IsSuccessStatusCode && mesResponse != null )
            {
                _logger.Info($"MES状态响应成功: returnCode={mesResponse.ReturnCode}, returnMesg={mesResponse.ReturnMesg}");
                if (mesResponse.IsSuccess==false)
                {
                    _logger.Warn("Mes ReturnMesg:{}", mesResponse.ReturnMesg);
                }
                return true;
            }
            else
            {
                var errorMsg = mesResponse == null
                    ? $"HTTP={response.StatusCode}, 响应体解析为空"
                    : $"returnCode={mesResponse.ReturnCode}, returnMesg={mesResponse.ReturnMesg}";
                _logger.Warn($"MES状态响应失败: {errorMsg}");
                return false;
            }
        }
        catch (HttpRequestException ex)
        {
            _logger.Error(ex, $"HTTP请求失败: PLC {request.PlcName}, 错误: {ex.Message}");
            return false;
        }
        catch (TaskCanceledException ex)
        {
            _logger.Warn($"HTTP请求超时: PLC {request.PlcName}, 超时时间: {_mesConfig.Timeout}ms");
            return false;
        }
        catch (Exception ex)
        {
            _logger.Error(ex, $"上传状态到MES时发生异常: PLC {request.PlcName}");
            _logger.Error(ex.Message);
            _logger.Error(ex.StackTrace);
            return false;
        }
    }

    /// <summary>
    /// 计算指数退避延迟
    /// </summary>
    private int CalculateBackoffDelay(int retryCount)
    {
        // 指数退避: baseDelay * 2^(retryCount-1)
        var delay = _mesConfig.RetryDelayMs * Math.Pow(2, retryCount - 1);
        var calculatedDelay = (int)Math.Min(delay, _mesConfig.MaxRetryDelayMs);
        
        _logger.Debug($"计算指数退避延迟: 重试次数={retryCount}, 基础延迟={_mesConfig.RetryDelayMs}ms, " +
                     $"计算延迟={calculatedDelay}ms");
        
        return calculatedDelay;
    }

    /// <summary>
    /// 获取报警队列中待上传的数量
    /// </summary>
    public int GetAlarmQueueCount()
    {
        return _alarmUploadQueue.Reader.Count;
    }

    /// <summary>
    /// 获取状态队列中待上传的数量
    /// </summary>
    public int GetStatusQueueCount()
    {
        return _statusUploadQueue.Reader.Count;
    }

    /// <summary>
    /// 获取队列中待上传的数量（兼容旧方法）
    /// </summary>
    public int GetQueueCount()
    {
        return GetAlarmQueueCount() + GetStatusQueueCount();
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _logger.Info("释放MES上传服务资源");

        _cts.Cancel();
        _alarmUploadQueue.Writer.Complete();
        _statusUploadQueue.Writer.Complete();
        
        lock (_httpClientLock)
        {
            _httpClient?.Dispose();
        }
        
        _cts.Dispose();

        _disposed = true;
    }
}
