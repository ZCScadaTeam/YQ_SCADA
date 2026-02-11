using DiskSort.DataCollection.Infrastructure;
using DiskSort.DataCollection.Models;
using DiskSortMachine.APP.DataCollection.Config;
using DiskSortMachine.APP.DataCollection.Models;
using DiskSortMachine.APP.Models;
using DiskSortMachine.APP.Services;
using INET.Tools;
using Scada.APP.DataCollection.Infrastructure;
using Scada.APP.DataCollection.Models;
using ZC.IOC;

namespace DiskSortMachine.APP.DataCollection.Services;

/// <summary>
/// 报警采集服务
/// 为每个PLC启动独立的采集任务，批量读取报警数据，检测状态变化并上传到MES
/// </summary>
public class AlarmCollectorService : IDisposable
{
    private readonly PlcConnectionPool _connectionPool;
    private readonly AlarmConfigLoader _configLoader;
    private readonly StateManager _stateManager;
    private readonly DatabaseService _databaseService;
    private readonly MesUploadService _mesUploadService;
    private readonly AppLogger _logger;
    private readonly CancellationTokenSource _cts;
    private readonly List<Task> _collectorTasks;
    private readonly Dictionary<string, List<AlarmDefinition>> _plcAlarmConfigs;
    private bool _disposed;

    public AlarmCollectorService(
        PlcConnectionPool connectionPool,
        AlarmConfigLoader configLoader,
        StateManager stateManager,
        DatabaseService databaseService,
        MesUploadService mesUploadService,
        [Inject(Name = "AlarmCollector")] AppLogger logger)
    {
        _connectionPool = connectionPool ?? throw new ArgumentNullException(nameof(connectionPool));
        _configLoader = configLoader ?? throw new ArgumentNullException(nameof(configLoader));
        _stateManager = stateManager ?? throw new ArgumentNullException(nameof(stateManager));
        _databaseService = databaseService ?? throw new ArgumentNullException(nameof(databaseService));
        _mesUploadService = mesUploadService ?? throw new ArgumentNullException(nameof(mesUploadService));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));

        _cts = new CancellationTokenSource();
        _collectorTasks = new List<Task>();
        _plcAlarmConfigs = new Dictionary<string, List<AlarmDefinition>>();
    }

    /// <summary>
    /// 启动报警采集服务
    /// </summary>
    public async Task StartAsync()
    {
        _logger.Info("启动报警采集服务");

        try
        {
            // 加载所有PLC的报警配置
            await LoadAlarmConfigsAsync();

            // 为每个PLC启动独立的采集任务
            var connections = _connectionPool.GetAllConnections();
            foreach (var connection in connections)
            {
                if (!connection.Enabled)
                {
                    _logger.Info($"PLC {connection.Name} 已禁用，跳过采集任务");
                    continue;
                }

                if (!_plcAlarmConfigs.ContainsKey(connection.Name))
                {
                    _logger.Warn($"PLC {connection.Name} 没有报警配置，跳过采集任务");
                    continue;
                }

                // 启动独立的采集任务
                var task = Task.Run(() => CollectPlcAlarmsAsync(connection.Name, _cts.Token));
                _collectorTasks.Add(task);

                _logger.Info($"已启动PLC {connection.Name} 的报警采集任务");
            }

            _logger.Info($"报警采集服务启动完成，共 {_collectorTasks.Count} 个采集任务");
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "启动报警采集服务失败");
            throw;
        }
    }

    /// <summary>
    /// 停止报警采集服务
    /// </summary>
    public async Task StopAsync()
    {
        _logger.Info("停止报警采集服务");

        try
        {
            // 发送取消信号
            _cts.Cancel();

            // 等待所有采集任务完成
            if (_collectorTasks.Count > 0)
            {
                await Task.WhenAll(_collectorTasks);
            }

            _logger.Info("报警采集服务已停止");
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "停止报警采集服务时发生异常");
        }
    }

    /// <summary>
    /// 加载所有PLC的报警配置
    /// </summary>
    private async Task LoadAlarmConfigsAsync()
    {
        _logger.Info("开始加载报警配置");

        var connections = _connectionPool.GetAllConnections();
        foreach (var connection in connections)
        {
            if (!connection.Enabled)
            {
                continue;
            }

            if (string.IsNullOrWhiteSpace(connection.AlarmConfigFile))
            {
                _logger.Warn($"PLC {connection.Name} 未配置报警配置文件");
                continue;
            }

            try
            {
                _logger.Info($"PLC {connection.Name} 配置: AddressParser={connection.AddressParser}, " +
                            $"StructuredDbBlock={connection.StructuredDbBlock}, " +
                            $"StructuredStartOffset={connection.StructuredStartOffset}");

                var alarms = await _configLoader.LoadFromExcelAsync(
                    connection.AlarmConfigFile,
                    connection.Name,
                    connection.AddressParser,
                    connection.StructuredDbBlock,
                    connection.StructuredStartOffset);

                if (alarms.Count > 0)
                {
                    _plcAlarmConfigs[connection.Name] = alarms;
                    _logger.Info($"PLC {connection.Name} 加载报警配置成功: {alarms.Count} 条");
                }
                else
                {
                    _logger.Warn($"PLC {connection.Name} 报警配置为空");
                }
            }
            catch (Exception ex)
            {
                _logger.Error(ex, $"加载PLC {connection.Name} 报警配置失败");
            }
        }

        _logger.Info($"报警配置加载完成，共 {_plcAlarmConfigs.Count} 个PLC");
    }

    /// <summary>
    /// 单个PLC的采集循环
    /// </summary>
    private async Task CollectPlcAlarmsAsync(string plcName, CancellationToken cancellationToken)
    {
        _logger.Info($"PLC {plcName} 采集任务启动");

        var connection = _connectionPool.GetConnection(plcName);
        if (connection == null)
        {
            _logger.Error($"未找到PLC连接: {plcName}");
            return;
        }

        var alarms = _plcAlarmConfigs[plcName];
        var scanInterval = connection.ScanInterval;
        var scanCount = 0;

       // _logger.Info($"PLC {plcName} 采集配置: 报警数={alarms.Count}, 扫描间隔={scanInterval}ms");

        while (!cancellationToken.IsCancellationRequested)
        {
            try
            {
                scanCount++;
                var scanStartTime = DateTime.Now;
                
                // 检查PLC连接状态
                if (!_connectionPool.IsConnected(plcName))
                {
                    _logger.Warn($"PLC {plcName} 未连接，尝试重连 (扫描周期 #{scanCount})");
                    
                    var reconnected = await _connectionPool.ReconnectAsync(plcName);
                    if (!reconnected)
                    {
                        // 重连失败，等待后继续
                        await Task.Delay(connection.ReconnectInterval, cancellationToken);
                        continue;
                    }
                }

                // 批量读取报警数据
                var currentStates = await BatchReadAlarmsAsync(connection, alarms);

                if (currentStates != null && currentStates.Count > 0)
                {
                    // 更新最后通信时间
                    _connectionPool.UpdateLastCommunicationTime(plcName);

                    // 检测状态变化
                    var changes = _stateManager.DetectChanges(plcName, currentStates);

                    // 处理状态变化
                    if (changes.Count > 0)
                    {
                        _logger.Info($"PLC {plcName} 检测到 {changes.Count} 个报警状态变化 (扫描周期 #{scanCount})");
                        await ProcessAlarmChangesAsync(plcName, connection, changes, alarms);
                    }

                    // 更新状态（仅内存）
                    _stateManager.UpdateStates(plcName, currentStates);
                    
                    // 计算扫描周期时间
                    var scanDuration = (DateTime.Now - scanStartTime).TotalMilliseconds;
                    //_logger.Debug($"PLC {plcName} 扫描周期 #{scanCount} 完成，耗时: {scanDuration:F0}ms");
                }

                // 等待扫描间隔
                await Task.Delay(scanInterval, cancellationToken);
            }
            catch (OperationCanceledException)
            {
                _logger.Info($"PLC {plcName} 采集任务收到取消信号");
                break;
            }
            catch (Exception ex)
            {
                _logger.Error(ex, $"PLC {plcName} 采集过程中发生异常 (扫描周期 #{scanCount})");
                
                // 标记PLC为离线
                _connectionPool.MarkAsOffline(plcName);

                // 等待后继续
                await Task.Delay(connection.ReconnectInterval, cancellationToken);
            }
        }

        _logger.Info($"PLC {plcName} 采集任务结束，共完成 {scanCount} 个扫描周期");
    }

    /// <summary>
    /// 批量读取报警数据
    /// </summary>
    private async Task<Dictionary<string, bool>?> BatchReadAlarmsAsync(
        PlcConnection connection,
        List<AlarmDefinition> alarms)
    {
        try
        {
            //_logger.Debug($"PLC {connection.Name} 开始批量读取报警数据，共 {alarms.Count} 个报警地址");
            
            // 使用BatchReadOptimizer按DB块分组
            var batchRequests = BatchReadOptimizer.GroupByDbBlock(alarms);

            if (batchRequests.Count == 0)
            {
                _logger.Warn($"PLC {connection.Name} 没有有效的批量读取请求");
                return null;
            }

            //_logger.Debug($"PLC {connection.Name} 批量读取优化: {alarms.Count} 个地址分为 {batchRequests.Count} 个批次");

            var allStates = new Dictionary<string, bool>();

            // 执行批量读取
            foreach (var request in batchRequests)
            {
                try
                {
                    // 读取字节数组
                    var readAddress = request.ReadAddress;
                    var byteCount = (ushort)request.ByteCount;

                    //_logger.Debug($"PLC {connection.Name} 读取: {readAddress}, 字节数: {byteCount}");

                    var result = await Task.Run(() => 
                        connection.Client.Read(readAddress, byteCount));

                    if (!result.IsSuccess)
                    {
                        _logger.Warn($"PLC {connection.Name} 读取失败: {readAddress}, 错误: {result.Message}");
                        continue;
                    }

                    // 从字节数组中提取报警状态
                    var states = BatchReadOptimizer.ExtractAlarmStates(
                        result.Content,
                        request.StartByte,
                        request.Alarms);

                    // 合并到总状态字典
                    foreach (var kvp in states)
                    {
                        allStates[kvp.Key] = kvp.Value;
                    }

                    // _logger.Debug($"PLC {connection.Name} 批量读取成功: {request}, 提取 {states.Count} 个状态");
                }
                catch (Exception ex)
                {
                    _logger.Error(ex, $"PLC {connection.Name} 批量读取异常: {request}");
                }
            }

            //_logger.Debug($"PLC {connection.Name} 批量读取完成，共获取 {allStates.Count} 个报警状态");
            return allStates;
        }
        catch (Exception ex)
        {
            _logger.Error(ex, $"PLC {connection.Name} 批量读取报警失败");
            return null;
        }
    }

    /// <summary>
    /// 处理报警状态变化
    /// </summary>
    private async Task ProcessAlarmChangesAsync(
        string plcName,
        PlcConnection connection,
        List<AlarmChange> changes,
        List<AlarmDefinition> alarms)
    {
        try
        {
            _logger.Info($"PLC {plcName} 开始处理 {changes.Count} 个报警状态变化");

            // 获取DeviceId，如果未配置则使用PlcName
            var deviceId = !string.IsNullOrEmpty(connection.DeviceId) ? connection.DeviceId : plcName;

            foreach (var change in changes)
            {
                try
                {
                    // 查找报警定义
                    var alarmDef = alarms.FirstOrDefault(a => a.CustomAddress == change.Address);
                    if (alarmDef == null)
                    {
                        _logger.Warn($"未找到报警定义: {change.Address}");
                        continue;
                    }

                    // 填充描述
                    change.Description = alarmDef.Description;

                    // 记录报警状态变化详情
                    var stateText = change.NewState ? "激活" : "解除";
                    _logger.Info($"报警{stateText}: PLC={plcName}, 地址={change.Address}, " +
                                 $"描述={alarmDef.Description}, 级别={alarmDef.Level}, " +
                                 $"类别={alarmDef.Category}");

                    // 创建报警记录
                    var record = new AlarmRecord
                    {
                        PlcName = plcName,
                        PlcIpAddress = _connectionPool.GetConnection(plcName)?.IpAddress ?? "",
                        AlarmAddress = change.Address,
                        AlarmCode = alarmDef.AlarmCode,
                        AlarmDescription = alarmDef.Description,
                        AlarmLevel = alarmDef.Level,
                        AlarmCategory = alarmDef.Category,
                        IsActive = change.NewState,
                        ActivationTime = change.ChangeTime,
                        DeactivationTime = change.NewState ? null : change.ChangeTime,
                        Duration = 0,
                        IsSyncedToMes = false,
                        MesSyncRetries = 0
                    };

                    // 写入数据库
                    var recordId = await _databaseService.InsertAlarmRecordAsync(record);

                    _logger.Info($"报警记录已保存到数据库: ID={recordId}, PLC={plcName}, " +
                                 $"地址={change.Address}, 状态={stateText}");

                    // 队列MES上传
                    var uploadRequest = new AlarmUploadRequest
                    {
                        AlarmRecordId = recordId,
                        PlcName = plcName,
                        DeviceId = deviceId, // 使用配置的DeviceId或PlcName
                        AlarmCode = alarmDef.AlarmCode,
                        Description = alarmDef.Description,
                        AlarmId = alarmDef.AlarmId, // 使用配置的AlarmId
                        Timestamp = change.ChangeTime,
                        IsActive = change.NewState,
                        RetryCount = 0
                    };

                    _mesUploadService.QueueUpload(uploadRequest);

                    _logger.Info($"报警已加入MES上传队列: AlarmId={alarmDef.AlarmId}, 代码={alarmDef.AlarmCode}, 状态={stateText}, DeviceId={deviceId}");
                }
                catch (Exception ex)
                {
                    _logger.Error(ex, $"处理报警变化失败: PLC={plcName}, 地址={change.Address}");
                }
            }
            
            _logger.Info($"PLC {plcName} 报警状态变化处理完成");
        }
        catch (Exception ex)
        {
            _logger.Error(ex, $"处理报警状态变化失败: PLC={plcName}");
        }
    }

    /// <summary>
    /// 获取采集任务数量
    /// </summary>
    public int GetCollectorTaskCount() => _collectorTasks.Count;

    /// <summary>
    /// 获取PLC报警配置
    /// </summary>
    public Dictionary<string, List<AlarmDefinition>> GetPlcAlarmConfigs() => _plcAlarmConfigs;

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _logger.Info("释放报警采集服务资源");
        _cts.Cancel();
        _cts.Dispose();
        _disposed = true;
    }
}
