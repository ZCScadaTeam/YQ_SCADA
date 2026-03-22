using DiskSort.DataCollection.Infrastructure;
using DiskSort.DataCollection.Models;
using DiskSortMachine.APP.DataCollection.Config;
using DiskSortMachine.APP.DataCollection.Models;
using DiskSortMachine.APP.Models;
using DiskSortMachine.APP.Services;
using System.Buffers.Binary;
using System.Text.Json;
using System.Text.RegularExpressions;
using INET.Tools;
using Scada.APP.DataCollection.Infrastructure;
using Scada.APP.DataCollection.Models;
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
    private readonly DatabaseService _databaseService;
    private readonly AppLogger _logger;
    private readonly CancellationTokenSource _cts;
    private readonly List<Task> _collectorTasks;
    private readonly Dictionary<string, List<StatusDefinition>> _plcStatusConfigs;
    private readonly StatusConfig _statusConfig;
    private bool _disposed;

    public StatusCollectorService(
        PlcConnectionPool connectionPool,
        MesUploadService mesUploadService,
        DatabaseService databaseService,
        StatusConfig statusConfig,
        [Inject(Name = "StatusCollector")] AppLogger logger)
    {
        _connectionPool = connectionPool ?? throw new ArgumentNullException(nameof(connectionPool));
        _mesUploadService = mesUploadService ?? throw new ArgumentNullException(nameof(mesUploadService));
        _databaseService = databaseService ?? throw new ArgumentNullException(nameof(databaseService));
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
        _logger.Info("停止设备状态采集服务");

        try
        {
            // 发送取消信号
            _cts.Cancel();

            // 等待所有采集任务完成
            if (_collectorTasks.Count > 0)
            {
                await Task.WhenAll(_collectorTasks);
            }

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
        var connections = _connectionPool.GetAllConnections();
        foreach (var connection in connections)
        {
            if (!connection.Enabled)
            {
                continue;
            }

            try
            {
                if (string.IsNullOrWhiteSpace(connection.EqptStatAddress))
                {
                    _logger.Warn($"PLC {connection.Name} 未配置 EqptStatAddress，跳过设备状态采集");
                    continue;
                }

                if (!TryParseDbByteAddress(connection.EqptStatAddress!, out var parsedAddress) || parsedAddress == null)
                {
                    _logger.Warn($"PLC {connection.Name} EqptStatAddress 格式无效: {connection.EqptStatAddress}");
                    continue;
                }

                // 设备状态只读取一个 int32l 地址，然后由数值映射为 PM/ENG/DOWN/IDLE/RUN/INIT
                var statusDefinitions = new List<StatusDefinition>
                {
                    new StatusDefinition
                    {
                        Name = "EqptStatRaw",
                        CustomAddress = connection.EqptStatAddress!,
                        ParsedAddress = parsedAddress,
                        DataType = "int32l",
                        Description = "设备状态原始int32l值",
                        Enabled = true
                    }
                };

                _plcStatusConfigs[connection.Name] = statusDefinitions;
                _logger.Info($"PLC {connection.Name} 加载状态配置成功: EqptStatAddress={connection.EqptStatAddress}");
            }
            catch (Exception ex)
            {
                _logger.Error(ex, $"加载PLC {connection.Name} 状态配置失败");
            }
        }

        _logger.Info($"设备状态配置加载完成，共 {_plcStatusConfigs.Count} 个PLC");
        await Task.CompletedTask;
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
        var pollInterval = connection.ScanInterval > 0 ? connection.ScanInterval : _statusConfig.UploadInterval;
        var collectCount = 0;
        string? lastEqptStat = null;

        _logger.Info($"PLC {plcName} 状态采集配置: 状态数={statusDefinitions.Count}, 轮询间隔={pollInterval}ms");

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

                    if (statusData.TryGetValue("EqptStatRaw", out var rawObj) && rawObj is int rawInt)
                    {
                        var eqptStat = MapEqptStat(rawInt);
                        if (!string.IsNullOrWhiteSpace(eqptStat) && !string.Equals(eqptStat, lastEqptStat, StringComparison.Ordinal))
                        {
                            // 仅当状态切换时才写库并上传MES
                            var procId = connection.ProcId;
                            var eqptId = connection.EqptId;

                            if (string.IsNullOrWhiteSpace(procId) || string.IsNullOrWhiteSpace(eqptId))
                            {
                                _logger.Warn($"PLC {plcName} 缺少 procId/eqptId，跳过MES上传 (procId={procId}, eqptId={eqptId})");
                                continue;
                            }

                            // 写入设备状态记录（仅变化）
                            var record = new PlcStatusRecord
                            {
                                PlcName = plcName,
                                PlcIpAddress = connection.IpAddress,
                                IsOnline = true,
                                LastCommunicationTime = DateTime.Now,
                                ActiveAlarmCount = 0,
                                StatusData = JsonSerializer.Serialize(new
                                {
                                    procId,
                                    eqptId,
                                    eqptStat,
                                    rawInt
                                }),
                                RecordTime = DateTime.Now
                            };

                            await _databaseService.InsertPlcStatusRecordAsync(record);
                            lastEqptStat = eqptStat;

                            // 队列MES上传
                            var uploadRequest = new StatusUploadRequest
                            {
                                PlcName = plcName,
                                PlcIpAddress = connection.IpAddress,
                                ProcId = procId,
                                EqptId = eqptId,
                                EqptStat = eqptStat,
                                RawEqptStat = rawInt,
                                Timestamp = DateTime.Now,
                                RetryCount = 0
                            };

                            _mesUploadService.QueueStatusUpload(uploadRequest);
                            var collectDuration = (DateTime.Now - collectStartTime).TotalMilliseconds;
                            _logger.Info($"PLC {plcName} 设备状态切换 -> {eqptStat} (raw={rawInt}, procId={procId}, eqptId={eqptId}) 入队MES, 耗时: {collectDuration:F0}ms");
                        }
                    }
                }

                // 等待下一次轮询
                await Task.Delay(pollInterval, cancellationToken);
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
            //_logger.Debug($"PLC {connection.Name} 开始读取状态数据，共 {statusDefinitions.Count} 个状态");
            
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

                        case "int32l":
                            value = await ReadInt32lAsync(connection, statusDef.ParsedAddress);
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
                        //_logger.Debug($"PLC {connection.Name} 读取状态成功: {statusDef.Name} = {value} ({statusDef.DataType})");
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

            //_logger.Debug($"PLC {connection.Name} 状态读取完成: 成功={successCount}, 失败={failCount}");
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
    /// 读取 int32l（4字节整数，按大端解析）
    /// </summary>
    private async Task<int?> ReadInt32lAsync(PlcConnection connection, SiemensAddress address)
    {
        try
        {
            // 读取4个字节（32位整数）
            var readAddress = $"DB{address.DbBlock}.{address.ByteOffset}";
            var result = await connection.Client.ReadAsync(readAddress, 4);

            if (result.IsSuccess && result.Content != null && result.Content.Length >= 4)
            {
                var bytes = result.Content.AsSpan(0, 4);
                var value = BinaryPrimitives.ReadInt32BigEndian(bytes);
                return value;
            }

            _logger.Warn($"读取int32l失败: {readAddress}, 错误: {result.Message}");
            return null;
        }
        catch (Exception ex)
        {
            _logger.Error(ex, $"读取int32l异常: DB{address.DbBlock}.{address.ByteOffset}");
            return null;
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
    /// 根据 int32l 原始值映射到 MES 设备状态字符
    /// </summary>
    private string? MapEqptStat(int rawValue)
    {
        return rawValue switch
        {
            0 => "DOWN",
            2 => "RUN",
            3 => "IDLE",
            4 => "PM",
            5 => "INIT",
            6 => "ENG",
            _ => null
        };
    }

    /// <summary>
    /// 解析类似 DB2000.2456 的地址为 SiemensAddress（BitOffset 固定为 0）
    /// </summary>
    private static bool TryParseDbByteAddress(string? customAddress, out SiemensAddress? result)
    {
        result = null;

        if (string.IsNullOrWhiteSpace(customAddress))
        {
            return false;
        }

        var addr = customAddress.Trim();
        var match = Regex.Match(addr, @"^DB(\d+)\.(\d+)$", RegexOptions.IgnoreCase);
        if (!match.Success)
        {
            return false;
        }

        if (!int.TryParse(match.Groups[1].Value, out var dbBlock))
        {
            return false;
        }

        if (!int.TryParse(match.Groups[2].Value, out var byteOffset))
        {
            return false;
        }

        // 设备状态地址示例使用 DB2000.xx，因此不能把 DB 块号限制在 1-999
        if (dbBlock < 0 || dbBlock > 65535)
        {
            return false;
        }

        if (byteOffset < 0 || byteOffset > 65535)
        {
            return false;
        }

        result = new SiemensAddress
        {
            DbBlock = dbBlock,
            ByteOffset = byteOffset,
            BitOffset = 0,
            OriginalAddress = addr
        };

        return true;
    }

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
