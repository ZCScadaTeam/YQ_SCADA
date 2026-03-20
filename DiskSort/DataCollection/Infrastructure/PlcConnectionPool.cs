using System.Collections.Concurrent;
using DiskSortMachine.APP.DataCollection.Config;
using DiskSortMachine.APP.Services.Base;
using INET.Tools;
using Scada.APP.DataCollection.Config;
using Scada.APP.DataCollection.Models;
using ZC.IOC;

namespace Scada.APP.DataCollection.Infrastructure;

/// <summary>
/// PLC连接池
/// 管理多个PLC的连接，支持独立连接、自动重连和连接状态监控
/// </summary>
public class PlcConnectionPool : IDisposable
{
    private readonly ConcurrentDictionary<string, PlcConnection> _connections;
    private readonly AppLogger _logger;
    private bool _disposed;

    public PlcConnectionPool([Inject(Name = "PlcConnectionPool")] AppLogger logger)
    {
        _connections = new ConcurrentDictionary<string, PlcConnection>();
        _logger = logger;
    }

    /// <summary>
    /// 初始化连接池，建立所有PLC连接
    /// </summary>
    /// <param name="configs">PLC配置列表</param>
    /// <returns>初始化任务</returns>
    public async Task InitializeAsync(List<PlcConfig> configs)
    {
        _logger.Info($"开始初始化PLC连接池，共 {configs.Count} 个PLC");

        var tasks = new List<Task>();

        foreach (var config in configs)
        {
            if (!config.Enabled)
            {
                _logger.Info($"PLC {config.Name} 已禁用，跳过连接");
                continue;
            }

            // 为每个PLC创建独立的连接任务
            tasks.Add(Task.Run(async () =>
            {
                try
                {
                    var connection = CreateConnection(config);
                    _connections[config.Name] = connection;

                    // 尝试建立连接
                    var result = await ConnectAsync(connection);
                    if (result)
                    {
                        _logger.Info($"PLC {config.Name} ({config.IpAddress}) 连接成功");
                    }
                    else
                    {
                        _logger.Warn($"PLC {config.Name} ({config.IpAddress}) 初始连接失败，将在后台重试");
                    }
                }
                catch (Exception ex)
                {
                    _logger.Error(ex, $"初始化PLC {config.Name} ({config.IpAddress}) 连接时发生异常");
                }
            }));
        }

        // 等待所有连接任务完成（不阻塞失败的连接）
        await Task.WhenAll(tasks);

        var onlineCount = _connections.Values.Count(c => c.IsOnline);
        _logger.Info($"PLC连接池初始化完成，在线: {onlineCount}/{_connections.Count}");
    }

    /// <summary>
    /// 获取PLC连接
    /// </summary>
    /// <param name="plcName">PLC名称</param>
    /// <returns>PLC连接对象，如果不存在返回null</returns>
    public PlcConnection? GetConnection(string plcName)
    {
        if (_connections.TryGetValue(plcName, out var connection))
        {
            return connection;
        }

        _logger.Warn($"未找到PLC连接: {plcName}");
        return null;
    }

    /// <summary>
    /// 检查PLC是否在线
    /// </summary>
    /// <param name="plcName">PLC名称</param>
    /// <returns>是否在线</returns>
    public bool IsConnected(string plcName)
    {
        if (_connections.TryGetValue(plcName, out var connection))
        {
            // 只检查我们自己维护的 IsOnline 标记
            // Client.IsConnected 可能在连接成功后有延迟
            return connection.IsOnline;
        }
        return false;
    }

    /// <summary>
    /// 重新连接PLC（使用指数退避策略）
    /// </summary>
    /// <param name="plcName">PLC名称</param>
    /// <returns>是否连接成功</returns>
    public async Task<bool> ReconnectAsync(string plcName)
    {
        if (!_connections.TryGetValue(plcName, out var connection))
        {
            _logger.Warn($"尝试重连不存在的PLC: {plcName}");
            return false;
        }

        // 计算指数退避延迟
        var backoffDelay = CalculateBackoffDelay(connection.ReconnectAttempts, connection.ReconnectInterval);
        
        _logger.Info($"PLC {plcName} 准备重连，尝试次数: {connection.ReconnectAttempts + 1}，" +
                    $"指数退避延迟: {backoffDelay}ms");

        // 等待退避时间
        await Task.Delay(backoffDelay);

        // 增加重连计数
        connection.ReconnectAttempts++;

        try
        {
            // 先关闭旧连接
            try
            {
                connection.Client.ConnectClose();
                _logger.Debug($"PLC {plcName} 旧连接已关闭");
            }
            catch
            {
                // 忽略关闭错误
            }

            // 尝试重新连接
            var result = await ConnectAsync(connection);
            
            if (result)
            {
                // 重连成功，重置计数器
                connection.ReconnectAttempts = 0;
                _logger.Info($"PLC {connection.Name} ({connection.IpAddress}) 重连成功 - 状态变化: 离线 -> 在线");
                return true;
            }
            else
            {
                _logger.Warn($"PLC {connection.Name} ({connection.IpAddress}) 重连失败，" +
                           $"已尝试 {connection.ReconnectAttempts} 次");
                return false;
            }
        }
        catch (Exception ex)
        {
            _logger.Error(ex, $"PLC {connection.Name} ({connection.IpAddress}) 重连时发生异常");
            return false;
        }
    }

    /// <summary>
    /// 获取所有PLC连接
    /// </summary>
    /// <returns>所有PLC连接的只读集合</returns>
    public IReadOnlyCollection<PlcConnection> GetAllConnections()
    {
        return _connections.Values.ToList().AsReadOnly();
    }

    /// <summary>
    /// 获取在线PLC数量
    /// </summary>
    /// <returns>在线PLC数量</returns>
    public int GetOnlineCount()
    {
        return _connections.Values.Count(c => c.IsOnline);
    }

    /// <summary>
    /// 更新PLC最后通信时间
    /// </summary>
    /// <param name="plcName">PLC名称</param>
    public void UpdateLastCommunicationTime(string plcName)
    {
        if (_connections.TryGetValue(plcName, out var connection))
        {
            connection.LastCommunicationTime = DateTime.Now;
        }
    }

    /// <summary>
    /// 标记PLC为离线状态
    /// </summary>
    /// <param name="plcName">PLC名称</param>
    public void MarkAsOffline(string plcName)
    {
        if (_connections.TryGetValue(plcName, out var connection))
        {
            var wasOnline = connection.IsOnline;
            connection.IsOnline = false;
            
            if (wasOnline)
            {
                _logger.Warn($"PLC连接状态变化: {connection.Name} ({connection.IpAddress}) - 在线 -> 离线");
            }
        }
    }

    /// <summary>
    /// 创建PLC连接对象
    /// </summary>
    private PlcConnection CreateConnection(PlcConfig config)
    {
        var client = PlcClientFactory.CreatePlcClient(config.PlcType, config.IpAddress, config.Port);
        client.ReceiveTimeOut = config.Timeout;

        return new PlcConnection
        {
            Name = config.Name,
            IpAddress = config.IpAddress,
            Port = config.Port,
            Client = client,
            IsOnline = false,
            LastCommunicationTime = DateTime.MinValue,
            ReconnectAttempts = 0,
            ScanInterval = config.ScanInterval,
            ReconnectInterval = config.ReconnectInterval,
            Timeout = config.Timeout,
            AlarmConfigFile = config.AlarmConfigFile,
            AddressParser = config.AddressParser,
            StructuredDbBlock = config.StructuredDbBlock,
            StructuredStartOffset = config.StructuredStartOffset,
            Enabled = config.Enabled,
            DeviceId = config.DeviceId, // 传递DeviceId配置（用于报警上报等）
            ProcId = config.ProcId,
            EqptId = config.EqptId,
            EqptStatAddress = config.EqptStatAddress
        };
    }

    /// <summary>
    /// 连接到PLC
    /// </summary>
    private async Task<bool> ConnectAsync(PlcConnection connection)
    {
        try
        {
            _logger.Info($"正在连接PLC: {connection.Name} ({connection.IpAddress}:{connection.Port})");
            
            var result = await Task.Run(() => connection.Client.ConnectServer());
            
            if (result.IsSuccess)
            {
                connection.IsOnline = true;
                connection.LastCommunicationTime = DateTime.Now;
                _logger.Info($"PLC连接成功: {connection.Name} ({connection.IpAddress}) - 状态变化: 离线 -> 在线");
                return true;
            }
            else
            {
                connection.IsOnline = false;
                _logger.Warn($"PLC连接失败: {connection.Name} ({connection.IpAddress}), 错误: {result.Message}");
                return false;
            }
        }
        catch (Exception ex)
        {
            connection.IsOnline = false;
            _logger.Error(ex, $"PLC连接异常: {connection.Name} ({connection.IpAddress})");
            return false;
        }
    }

    /// <summary>
    /// 计算指数退避延迟
    /// </summary>
    /// <param name="attemptCount">尝试次数</param>
    /// <param name="baseInterval">基础间隔（毫秒）</param>
    /// <returns>延迟时间（毫秒）</returns>
    private int CalculateBackoffDelay(int attemptCount, int baseInterval)
    {
        // 指数退避: baseInterval * 2^attemptCount
        // 最大延迟30秒
        const int maxDelay = 30000;
        
        if (attemptCount == 0)
        {
            return baseInterval;
        }

        var delay = baseInterval * Math.Pow(2, attemptCount);
        return (int)Math.Min(delay, maxDelay);
    }

    /// <summary>
    /// 释放资源
    /// </summary>
    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _logger.Info("正在关闭PLC连接池...");

        foreach (var connection in _connections.Values)
        {
            try
            {
                connection.Client.ConnectClose();
                connection.Client.Dispose();
                _logger.Info($"PLC {connection.Name} 连接已关闭");
            }
            catch (Exception ex)
            {
                _logger.Error(ex, $"关闭PLC {connection.Name} 连接时发生异常");
            }
        }

        _connections.Clear();
        _disposed = true;

        _logger.Info("PLC连接池已关闭");
    }
}
