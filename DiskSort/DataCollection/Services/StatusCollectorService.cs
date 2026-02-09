using DiskSort.DataCollection.Infrastructure;
using DiskSort.DataCollection.Models;
using DiskSortMachine.APP.DataCollection.Config;
using DiskSortMachine.APP.DataCollection.Infrastructure;
using DiskSortMachine.APP.DataCollection.Models;
using INET.Tools;
using ZC.IOC;

namespace DiskSortMachine.APP.DataCollection.Services;

/// <summary>
/// 设备状态采集服务
/// 定时采集PLC设备状态并上传到MES系统
/// </summary>
public class StatusCollectorService : IDisposable
{
    private readonly PlcConnectionPool _connectionPool;
    private readonly MesUploadService _mesUploadService;
    private readonly AppLogger _logger;
    private readonly CancellationTokenSource _cts;
    private readonly List<Task> _collectorTasks;
    private readonly Dictionary<string, List<StatusDefinition>> _plcStatusConfigs;
    private readonly StatusConfig _statusConfig;
    private bool _disposed;
    private bool _isRunning;

    public StatusCollectorService(
        PlcConnectionPool connectionPool,
        MesUploadService mesUploadService,
        StatusConfig statusConfig,
        [Inject(Name = "StatusCollector")] AppLogger logger)
    {
        _connectionPool = connectionPool ?? throw new ArgumentNullException(nameof(connectionPool));
        _mesUploadService = mesUploadService ?? throw new ArgumentNullException(nameof(mesUploadService));
        _statusConfig = statusConfig ?? throw new ArgumentNullException(nameof(statusConfig));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));

        _cts = new CancellationTokenSource();
        _collectorTasks = new List<Task>();
        _plcStatusConfigs = new Dictionary<string, List<StatusDefinition>>();
    }

    /// <summary>
    /// 启动设备状态采集服务
    /// </summary>
    public async Task StartAsync()
    {
        if (_isRunning)
        {
            _logger.Warn("设备状态采集服务已在运行中");
            return;
        }

        if (!_statusConfig.Enabled)
        {
            _logger.Info("设备状态采集服务已禁用");
            return;
        }

        _logger.Info("启动设备状态采集服务");

        try
        {
            // 加载所有PLC的状态配置
            await LoadStatusConfigsAsync();

            // 为每个PLC启动独立的采集任务
            var connections = _connectionPool.GetAllConnections();
            foreach (var connection in connections)
            {
                if (!connection.Enabled)
                {
                    _logger.Info($"PLC {connection.Name} 已禁用，跳过状态采集任务");
                    continue;
                }

                if (!_plcStatusConfigs.ContainsKey(connection.Name) || 
                    _plcStatusConfigs[connection.Name].Count == 0)
                {
                    _logger.Info($"PLC {connection.Name} 没有状态配置，跳过状态采集任务");
                    continue;
                }

                // 启动独立的采集任务
                var task = Task.Run(() => CollectPlcStatusAsync(connection.Name, _cts.Token));
                _collectorTasks.Add(task);

                _logger.Info($"已启动PLC {connection.Name} 的状态采集任务");
            }

            _isRunning = true;
            _logger.Info($"设备状态采集服务启动完成，共 {_collectorTasks.Count} 个采集任务");
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "启动设备状态采集服务失败");
            throw;
        }
    }

    /// <summary>
    /// 停止设备状态采集服务
    /// </summary>
    public async Task StopAsync()
    {
        if (!_isRunning)
        {
            _logger.Warn("设备状态采集服务未运行");
            return;
        }

        _logger.Info("停止设备状态采集服务");

        try
        {
            // 发送取消信号
            _cts.Cancel();

            // 等待所有采集任务完成
            await Task.WhenAll(_collectorTasks);

            _isRunning = false;
            _logger.Info("设备状态采集服务已停止");
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "停止设备状态采集服务时发生异常");
        }
    }

    /// <summary>
    /// 加载所有PLC的状态配置
    /// </summary>
    private async Task LoadStatusConfigsAsync()
    {
        _logger.Info("开始加载设备状态配置");

        // 这里暂时使用硬编码的状态配置
        // 后续可以从JSON或Excel文件加载
        var connections = _connectionPool.GetAllConnections();
        foreach (var connection in connections)
        {
            if (!connection.Enabled)
            {
                continue;
            }

            try
            {
                // 创建示例状态配置
                var statusDefinitions = new List<StatusDefinition>
                {
                    new StatusDefinition
                    {
                        Name = "运行状态",
                        CustomAddress = "DBnBit-1000000",
                        DataType = "bool",
                        Description = "设备运行状态",
                        Enabled = true
                    },
                    new StatusDefinition
                    {
                        Name = "故障状态",
                        CustomAddress = "DBnBit-1000001",
                        DataType = "bool",
                        Description = "设备故障状态",
                        Enabled = true
                    },
                    new StatusDefinition
                    {
                        Name = "生产计数",
                        CustomAddress = "DBnBit-1000100",
                        DataType = "int",
                        Description = "生产计数器",
                        Enabled = true
                    }
                };

                // 解析地址
                foreach (var statusDef in statusDefinitions)
                {
                    if (AddressParser.TryParse(statusDef.CustomAddress, out var parsedAddress))
                    {
                        statusDef.ParsedAddress = parsedAddress;
                    }
                    else
                    {
                        _logger.Warn($"PLC {connection.Name} 状态地址解析失败: {statusDef.CustomAddress}");
                    }
                }

                // 只保留解析成功的状态定义
                var validStatuses = statusDefinitions
                    .Where(s => s.Enabled && s.ParsedAddress != null)
                    .ToList();

                if (validStatuses.Count > 0)
                {
                    _plcStatusConfigs[connection.Name] = validStatuses;
                    _logger.Info($"PLC {connection.Name} 加载状态配置成功: {validStatuses.Count} 条");
                }

                await Task.CompletedTask;
            }
            catch (Exception ex)
            {
                _logger.Error(ex, $"加载PLC {connection.Name} 状态配置失败");
            }
        }

        _logger.Info($"设备状态配置加载完成，共 {_plcStatusConfigs.Count} 个PLC");
    }

    /// <summary>
    /// 单个PLC的状态采集循环
    /// </summary>
    private async Task CollectPlcStatusAsync(string plcName, CancellationToken cancellationToken)
    {
        _logger.Info($"PLC {plcName} 状态采集任务启动");

        var connection = _connectionPool.GetConnection(plcName);
        if (connection == null)
        {
            _logger.Error($"未找到PLC连接: {plcName}");
            return;
        }

        var statusDefinitions = _plcStatusConfigs[plcName];
        var uploadInterval = _statusConfig.UploadInterval;
        var collectCount = 0;

        _logger.Info($"PLC {plcName} 状态采集配置: 状态数={statusDefinitions.Count}, 上传间隔={uploadInterval}ms");

        while (!cancellationToken.IsCancellationRequested)
        {
            try
            {
                collectCount++;
                var collectStartTime = DateTime.Now;
                
                // 检查PLC连接状态
                if (!_connectionPool.IsConnected(plcName))
                {
                    _logger.Warn($"PLC {plcName} 未连接，等待重连 (采集周期 #{collectCount})");
                    await Task.Delay(connection.ReconnectInterval, cancellationToken);
                    continue;
                }

                // 读取所有状态数据
                var statusData = await ReadAllStatusAsync(connection, statusDefinitions);

                if (statusData != null && statusData.Count > 0)
                {
                    // 更新最后通信时间
                    _connectionPool.UpdateLastCommunicationTime(plcName);

                    // 创建上传请求
                    var uploadRequest = new StatusUploadRequest
                    {
                        PlcName = plcName,
                        PlcIpAddress = connection.IpAddress,
                        StatusData = statusData,
                        Timestamp = DateTime.Now,
                        RetryCount = 0
                    };

                    // 队列MES上传
                    _mesUploadService.QueueStatusUpload(uploadRequest);

                    var collectDuration = (DateTime.Now - collectStartTime).TotalMilliseconds;
                    _logger.Info($"PLC {plcName} 状态数据已加入上传队列 (采集周期 #{collectCount}): " +
                               $"{statusData.Count} 个状态, 耗时: {collectDuration:F0}ms");
                }

                // 等待上传间隔
                await Task.Delay(uploadInterval, cancellationToken);
            }
            catch (OperationCanceledException)
            {
                _logger.Info($"PLC {plcName} 状态采集任务收到取消信号");
                break;
            }
            catch (Exception ex)
            {
                _logger.Error(ex, $"PLC {plcName} 状态采集过程中发生异常 (采集周期 #{collectCount})");

                // 标记PLC为离线
                _connectionPool.MarkAsOffline(plcName);

                // 等待后继续
                await Task.Delay(connection.ReconnectInterval, cancellationToken);
            }
        }

        _logger.Info($"PLC {plcName} 状态采集任务结束，共完成 {collectCount} 个采集周期");
    }

    /// <summary>
    /// 读取所有状态数据
    /// </summary>
    private async Task<Dictionary<string, object>?> ReadAllStatusAsync(
        PlcConnection connection,
        List<StatusDefinition> statusDefinitions)
    {
        try
        {
            _logger.Debug($"PLC {connection.Name} 开始读取状态数据，共 {statusDefinitions.Count} 个状态");
            
            var statusData = new Dictionary<string, object>();
            var successCount = 0;
            var failCount = 0;

            foreach (var statusDef in statusDefinitions)
            {
                if (statusDef.ParsedAddress == null)
                {
                    continue;
                }

                try
                {
                    object? value = null;

                    // 根据数据类型读取
                    switch (statusDef.DataType.ToLower())
                    {
                        case "bool":
                            value = await ReadBoolAsync(connection, statusDef.ParsedAddress);
                            break;

                        case "int":
                            value = await ReadIntAsync(connection, statusDef.ParsedAddress);
                            break;

                        case "float":
                            value = await ReadFloatAsync(connection, statusDef.ParsedAddress);
                            break;

                        case "string":
                            value = await ReadStringAsync(connection, statusDef.ParsedAddress, statusDef.StringLength);
                            break;

                        default:
                            _logger.Warn($"不支持的数据类型: {statusDef.DataType}");
                            continue;
                    }

                    if (value != null)
                    {
                        statusData[statusDef.Name] = value;
                        successCount++;
                        _logger.Debug($"PLC {connection.Name} 读取状态成功: {statusDef.Name} = {value} ({statusDef.DataType})");
                    }
                    else
                    {
                        failCount++;
                    }
                }
                catch (Exception ex)
                {
                    failCount++;
                    _logger.Error(ex, $"PLC {connection.Name} 读取状态失败: {statusDef.Name}");
                }
            }

            _logger.Debug($"PLC {connection.Name} 状态读取完成: 成功={successCount}, 失败={failCount}");
            return statusData;
        }
        catch (Exception ex)
        {
            _logger.Error(ex, $"PLC {connection.Name} 读取状态数据失败");
            return null;
        }
    }

    /// <summary>
    /// 读取布尔值
    /// </summary>
    private Task<bool?> ReadBoolAsync(PlcConnection connection, SiemensAddress address)
    {
        try
        {
            var readAddress = address.FullAddress;
            var result = connection.Client.ReadBool(readAddress);

            if (result.IsSuccess)
            {
                return Task.FromResult<bool?>(result.Content);
            }

            _logger.Warn($"读取布尔值失败: {readAddress}, 错误: {result.Message}");
            return Task.FromResult<bool?>(null);
        }
        catch (Exception ex)
        {
            _logger.Error(ex, $"读取布尔值异常: {address.FullAddress}");
            return Task.FromResult<bool?>(null);
        }
    }

    /// <summary>
    /// 读取整数值
    /// </summary>
    private Task<int?> ReadIntAsync(PlcConnection connection, SiemensAddress address)
    {
        try
        {
            // 读取2个字节（16位整数）
            var readAddress = $"DB{address.DbBlock}.{address.ByteOffset}";
            var result = connection.Client.ReadInt16(readAddress);

            if (result.IsSuccess)
            {
                return Task.FromResult<int?>(result.Content);
            }

            _logger.Warn($"读取整数值失败: {readAddress}, 错误: {result.Message}");
            return Task.FromResult<int?>(null);
        }
        catch (Exception ex)
        {
            _logger.Error(ex, $"读取整数值异常: {address.FullAddress}");
            return Task.FromResult<int?>(null);
        }
    }

    /// <summary>
    /// 读取浮点数值
    /// </summary>
    private Task<float?> ReadFloatAsync(PlcConnection connection, SiemensAddress address)
    {
        try
        {
            // 读取4个字节（32位浮点数）
            var readAddress = $"DB{address.DbBlock}.{address.ByteOffset}";
            var result = connection.Client.Read(readAddress, 4);

            if (result.IsSuccess && result.Content != null && result.Content.Length >= 4)
            {
                // 将字节数组转换为float（大端序）
                var floatValue = BitConverter.ToSingle(result.Content, 0);
                return Task.FromResult<float?>(floatValue);
            }

            _logger.Warn($"读取浮点数值失败: {readAddress}, 错误: {result.Message}");
            return Task.FromResult<float?>(null);
        }
        catch (Exception ex)
        {
            _logger.Error(ex, $"读取浮点数值异常: {address.FullAddress}");
            return Task.FromResult<float?>(null);
        }
    }

    /// <summary>
    /// 读取字符串值
    /// </summary>
    private Task<string?> ReadStringAsync(PlcConnection connection, SiemensAddress address, int length)
    {
        try
        {
            if (length <= 0)
            {
                length = 10; // 默认长度
            }

            var readAddress = $"DB{address.DbBlock}.{address.ByteOffset}";
            var result = connection.Client.ReadString(readAddress, (ushort)length);

            if (result.IsSuccess)
            {
                return Task.FromResult<string?>(result.Content);
            }

            _logger.Warn($"读取字符串值失败: {readAddress}, 错误: {result.Message}");
            return Task.FromResult<string?>(null);
        }
        catch (Exception ex)
        {
            _logger.Error(ex, $"读取字符串值异常: {address.FullAddress}");
            return Task.FromResult<string?>(null);
        }
    }

    /// <summary>
    /// 获取运行状态
    /// </summary>
    public bool IsRunning => _isRunning;

    /// <summary>
    /// 获取采集任务数量
    /// </summary>
    public int GetCollectorTaskCount() => _collectorTasks.Count;

    /// <summary>
    /// 获取PLC状态配置
    /// </summary>
    public Dictionary<string, List<StatusDefinition>> GetPlcStatusConfigs() => _plcStatusConfigs;

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _logger.Info("释放设备状态采集服务资源");

        _cts.Cancel();
        _cts.Dispose();

        _disposed = true;
    }
}
