using DiskSort.DataCollection.Infrastructure;
using DiskSortMachine.APP.DataCollection.Config;
using DiskSortMachine.APP.DataCollection.Infrastructure;
using INET.Tools;
using ZC.IOC;

namespace DiskSortMachine.APP.DataCollection.Services;

/// <summary>
/// PLC数据采集平台主服务
/// 协调所有子服务的启动和停止，管理整个数据采集平台的生命周期
/// </summary>
public class PlcDataCollectionService : IDisposable
{
    private readonly PlcConnectionPool _connectionPool;
    private readonly AlarmConfigLoader _configLoader;
    private readonly StateManager _stateManager;
    private readonly DatabaseService _databaseService;
    private readonly MesUploadService _mesUploadService;
    private readonly AlarmCollectorService _alarmCollectorService;
    private readonly StatusCollectorService _statusCollectorService;
    private readonly DataCollectionConfigLoader _configLoaderService;
    private readonly AppLogger _logger;
    private bool _disposed;
    private bool _isRunning;

    public PlcDataCollectionService(
        PlcConnectionPool connectionPool,
        AlarmConfigLoader configLoader,
        StateManager stateManager,
        DatabaseService databaseService,
        MesUploadService mesUploadService,
        AlarmCollectorService alarmCollectorService,
        StatusCollectorService statusCollectorService,
        DataCollectionConfigLoader configLoaderService,
        [Inject(Name = "PlcDataCollection")] AppLogger logger)
    {
        _connectionPool = connectionPool ?? throw new ArgumentNullException(nameof(connectionPool));
        _configLoader = configLoader ?? throw new ArgumentNullException(nameof(configLoader));
        _stateManager = stateManager ?? throw new ArgumentNullException(nameof(stateManager));
        _databaseService = databaseService ?? throw new ArgumentNullException(nameof(databaseService));
        _mesUploadService = mesUploadService ?? throw new ArgumentNullException(nameof(mesUploadService));
        _alarmCollectorService = alarmCollectorService ?? throw new ArgumentNullException(nameof(alarmCollectorService));
        _statusCollectorService = statusCollectorService ?? throw new ArgumentNullException(nameof(statusCollectorService));
        _configLoaderService = configLoaderService ?? throw new ArgumentNullException(nameof(configLoaderService));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// 启动数据采集平台
    /// </summary>
    public async Task StartAsync()
    {
        if (_isRunning)
        {
            _logger.Warn("数据采集平台已在运行中");
            return;
        }

        _logger.Info("========================================");
        _logger.Info("启动PLC数据采集平台");
        _logger.Info("========================================");

        try
        {
            // 1. 加载和验证配置
            _logger.Info("步骤 1/7: 加载配置文件");
            await LoadAndValidateConfigsAsync();

            // 2. 初始化数据库
            _logger.Info("步骤 2/7: 初始化数据库");
            await InitializeDatabaseAsync();

            // 3. 初始化PLC连接池
            _logger.Info("步骤 3/7: 初始化PLC连接池");
            await InitializePlcConnectionPoolAsync();

            // 4. 加载报警状态缓存
            _logger.Info("步骤 4/7: 加载报警状态缓存");
            await LoadAlarmStateCacheAsync();

            // 5. 启动MES上传服务
            _logger.Info("步骤 5/7: 启动MES上传服务");
            StartMesUploadService();

            // 6. 启动报警采集服务
            _logger.Info("步骤 6/7: 启动报警采集服务");
            await StartAlarmCollectorServiceAsync();

            // 7. 启动设备状态采集服务
            _logger.Info("步骤 7/7: 启动设备状态采集服务");
            await StartStatusCollectorServiceAsync();

            _isRunning = true;

            _logger.Info("========================================");
            _logger.Info("PLC数据采集平台启动完成");
            _logger.Info($"PLC连接数: {_connectionPool.GetAllConnections().Count}");
            _logger.Info($"报警采集任务数: {_alarmCollectorService.GetCollectorTaskCount()}");
            _logger.Info($"状态采集任务数: {_statusCollectorService.GetCollectorTaskCount()}");
            _logger.Info("========================================");
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "启动PLC数据采集平台失败");
            
            // 启动失败时清理资源
            await CleanupAsync();
            
            throw;
        }
    }

    /// <summary>
    /// 停止数据采集平台
    /// </summary>
    public async Task StopAsync()
    {
        if (!_isRunning)
        {
            _logger.Warn("数据采集平台未运行");
            return;
        }

        _logger.Info("========================================");
        _logger.Info("停止PLC数据采集平台");
        _logger.Info("========================================");

        try
        {
            // 1. 停止报警采集服务
            _logger.Info("步骤 1/4: 停止报警采集服务");
            await _alarmCollectorService.StopAsync();

            // 2. 停止设备状态采集服务
            _logger.Info("步骤 2/4: 停止设备状态采集服务");
            await _statusCollectorService.StopAsync();

            // 3. 停止MES上传服务
            _logger.Info("步骤 3/4: 停止MES上传服务");
            await _mesUploadService.StopAsync();

            // 4. 关闭PLC连接
            _logger.Info("步骤 4/4: 关闭PLC连接");
            _connectionPool.Dispose();

            _isRunning = false;

            _logger.Info("========================================");
            _logger.Info("PLC数据采集平台已停止");
            _logger.Info("========================================");
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "停止PLC数据采集平台时发生异常");
        }
    }

    /// <summary>
    /// 加载和验证配置
    /// </summary>
    private async Task LoadAndValidateConfigsAsync()
    {
        try
        {
            // 加载PLC配置
            var plcConfigRoot = _configLoaderService.LoadPlcConfig();
            var plcValidation = _configLoaderService.ValidatePlcConfig(plcConfigRoot);
            
            if (!plcValidation.IsValid)
            {
                _logger.Error($"PLC配置验证失败:\n{plcValidation}");
                throw new InvalidOperationException("PLC配置验证失败");
            }
            
            _logger.Info($"PLC配置验证通过，共 {plcConfigRoot.PlcConfigs.Count} 个PLC");

            // 加载MES配置
            var mesConfigRoot = _configLoaderService.LoadMesConfig();
            var mesValidation = _configLoaderService.ValidateMesConfig(mesConfigRoot);
            
            if (!mesValidation.IsValid)
            {
                _logger.Error($"MES配置验证失败:\n{mesValidation}");
                throw new InvalidOperationException("MES配置验证失败");
            }
            
            _logger.Info($"MES配置验证通过，状态: {(mesConfigRoot.MesConfig.Enabled ? "启用" : "禁用")}");

            // 加载数据库配置
            var dbConfigRoot = _configLoaderService.LoadDatabaseConfig();
            var dbValidation = _configLoaderService.ValidateDatabaseConfig(dbConfigRoot);
            
            if (!dbValidation.IsValid)
            {
                _logger.Error($"数据库配置验证失败:\n{dbValidation}");
                throw new InvalidOperationException("数据库配置验证失败");
            }
            
            _logger.Info("数据库配置验证通过");

            await Task.CompletedTask;
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "加载和验证配置失败");
            throw;
        }
    }

    /// <summary>
    /// 初始化数据库
    /// </summary>
    private Task InitializeDatabaseAsync()
    {
        try
        {
            // 数据库已在 DatabaseService 构造函数中初始化
            _logger.Info("数据库初始化完成");
            return Task.CompletedTask;
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "初始化数据库失败");
            throw;
        }
    }

    /// <summary>
    /// 初始化PLC连接池
    /// </summary>
    private async Task InitializePlcConnectionPoolAsync()
    {
        try
        {
            // 加载PLC配置
            var plcConfigRoot = _configLoaderService.LoadPlcConfig();
            
            // 初始化连接池
            await _connectionPool.InitializeAsync(plcConfigRoot.PlcConfigs);
            
            // 统计连接状态
            var connections = _connectionPool.GetAllConnections();
            var onlineCount = connections.Count(c => c.IsOnline);
            var offlineCount = connections.Count(c => !c.IsOnline);
            
            _logger.Info($"PLC连接池初始化完成: 总数={connections.Count}, 在线={onlineCount}, 离线={offlineCount}");
            
            // 记录每个PLC的连接状态
            foreach (var conn in connections)
            {
                var status = conn.IsOnline ? "在线" : "离线";
                _logger.Info($"  - {conn.Name} ({conn.IpAddress}): {status}");
            }
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "初始化PLC连接池失败");
            throw;
        }
    }

    /// <summary>
    /// 加载报警状态缓存
    /// </summary>
    private async Task LoadAlarmStateCacheAsync()
    {
        try
        {
            await _stateManager.LoadLastStatesAsync();
            _logger.Info("报警状态缓存加载完成");
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "加载报警状态缓存失败");
            throw;
        }
    }

    /// <summary>
    /// 启动MES上传服务
    /// </summary>
    private void StartMesUploadService()
    {
        try
        {
            _mesUploadService.Start();
            _logger.Info("MES上传服务启动完成");
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "启动MES上传服务失败");
            throw;
        }
    }

    /// <summary>
    /// 启动报警采集服务
    /// </summary>
    private async Task StartAlarmCollectorServiceAsync()
    {
        try
        {
            await _alarmCollectorService.StartAsync();
            _logger.Info("报警采集服务启动完成");
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "启动报警采集服务失败");
            throw;
        }
    }

    /// <summary>
    /// 启动设备状态采集服务
    /// </summary>
    private async Task StartStatusCollectorServiceAsync()
    {
        try
        {
            await _statusCollectorService.StartAsync();
            _logger.Info("设备状态采集服务启动完成");
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "启动设备状态采集服务失败");
            throw;
        }
    }

    /// <summary>
    /// 清理资源
    /// </summary>
    private async Task CleanupAsync()
    {
        try
        {
            _logger.Info("清理资源");

            // 停止所有服务
            if (_alarmCollectorService.IsRunning)
            {
                await _alarmCollectorService.StopAsync();
            }

            if (_statusCollectorService.IsRunning)
            {
                await _statusCollectorService.StopAsync();
            }

            await _mesUploadService.StopAsync();

            // 关闭连接
            _connectionPool.Dispose();

            _logger.Info("资源清理完成");
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "清理资源时发生异常");
        }
    }

    /// <summary>
    /// 获取运行状态
    /// </summary>
    public bool IsRunning => _isRunning;

    /// <summary>
    /// 获取系统状态摘要
    /// </summary>
    public SystemStatusSummary GetSystemStatus()
    {
        var connections = _connectionPool.GetAllConnections();
        
        return new SystemStatusSummary
        {
            IsRunning = _isRunning,
            TotalPlcCount = connections.Count,
            OnlinePlcCount = connections.Count(c => c.IsOnline),
            OfflinePlcCount = connections.Count(c => !c.IsOnline),
            AlarmCollectorTaskCount = _alarmCollectorService.GetCollectorTaskCount(),
            StatusCollectorTaskCount = _statusCollectorService.GetCollectorTaskCount(),
            MesAlarmQueueCount = _mesUploadService.GetAlarmQueueCount(),
            MesStatusQueueCount = _mesUploadService.GetStatusQueueCount()
        };
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _logger.Info("释放PLC数据采集平台资源");

        // 同步停止
        StopAsync().GetAwaiter().GetResult();

        // 释放服务
        _alarmCollectorService.Dispose();
        _statusCollectorService.Dispose();
        _mesUploadService.Dispose();
        _connectionPool.Dispose();

        _disposed = true;
    }
}

/// <summary>
/// 系统状态摘要
/// </summary>
public class SystemStatusSummary
{
    public bool IsRunning { get; set; }
    public int TotalPlcCount { get; set; }
    public int OnlinePlcCount { get; set; }
    public int OfflinePlcCount { get; set; }
    public int AlarmCollectorTaskCount { get; set; }
    public int StatusCollectorTaskCount { get; set; }
    public int MesAlarmQueueCount { get; set; }
    public int MesStatusQueueCount { get; set; }

    public override string ToString()
    {
        return $"运行状态: {(IsRunning ? "运行中" : "已停止")}\n" +
               $"PLC连接: {OnlinePlcCount}/{TotalPlcCount} 在线\n" +
               $"报警采集任务: {AlarmCollectorTaskCount}\n" +
               $"状态采集任务: {StatusCollectorTaskCount}\n" +
               $"MES报警队列: {MesAlarmQueueCount}\n" +
               $"MES状态队列: {MesStatusQueueCount}";
    }
}
