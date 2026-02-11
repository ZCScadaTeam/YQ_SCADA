using DiskSortMachine.APP.Models;
using INET.Tools;
using System.Text.Json;
using ZC.IOC;

namespace DiskSortMachine.APP.Services;

/// <summary>
/// 统计数据持久化服务
/// </summary>
public class StatisticsService
{
    private readonly AppLogger _logger;
    private readonly string _dataFilePath;
    private readonly object _lock = new object();
    private StatisticsData _currentData;
    private System.Timers.Timer? _autoSaveTimer;

    public StatisticsService([Inject(Name = "@Statistics")] AppLogger logger)
    {
        _logger = logger;
        
        // 数据文件路径：程序目录/Data/statistics.json
        var dataDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Data");
        if (!Directory.Exists(dataDir))
        {
            Directory.CreateDirectory(dataDir);
        }
        _dataFilePath = Path.Combine(dataDir, "statistics.json");

        _currentData = LoadData();

        // 检查是否需要重置（跨天）
        //CheckAndResetIfNewDay();

        // 启动自动保存定时器（每30秒保存一次）
        //StartAutoSave();

        _logger.Info($"统计数据服务初始化完成，数据文件：{_dataFilePath}");
    }

    /// <summary>
    /// 加载统计数据
    /// </summary>
    private StatisticsData LoadData()
    {
        try
        {
            if (File.Exists(_dataFilePath))
            {
                var json = File.ReadAllText(_dataFilePath);
                var data = JsonSerializer.Deserialize<StatisticsData>(json);
                if (data != null)
                {
                    _logger.Info($"加载统计数据成功，最后更新时间：{data.LastUpdated}");
                    return data;
                }
            }
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "加载统计数据失败，使用默认数据");
        }

        return new StatisticsData();
    }

    /// <summary>
    /// 保存统计数据
    /// </summary>
    public void SaveData()
    {
        lock (_lock)
        {
            try
            {
                _currentData.LastUpdated = DateTime.Now;
                var options = new JsonSerializerOptions
                {
                    WriteIndented = true
                };
                var json = JsonSerializer.Serialize(_currentData, options);
                File.WriteAllText(_dataFilePath, json);
                _logger.Debug("统计数据保存成功");
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "保存统计数据失败");
            }
        }
    }

    /// <summary>
    /// 检查并重置（如果是新的一天）
    /// </summary>
    private void CheckAndResetIfNewDay()
    {
        var lastDate = _currentData.LastUpdated.Date;
        var today = DateTime.Now.Date;

        if (lastDate < today)
        {
            _logger.Info($"检测到跨天，重置统计数据（上次：{lastDate:yyyy-MM-dd}，今天：{today:yyyy-MM-dd}）");
            ResetDailyStats();
            SaveData();
        }
    }

    /// <summary>
    /// 重置每日统计（保留索引）
    /// </summary>
    private void ResetDailyStats()
    {
        lock (_lock)
        {
            // 分流线
            _currentData.FlowLine.TodayTotalCount = 0;
            _currentData.FlowLine.TodayLeftCount = 0;
            _currentData.FlowLine.TodayRightCount = 0;
            _currentData.FlowLine.TodayStraightCount = 0;

            // 收包机
            _currentData.PackageMachine.TodayProcessedCount = 0;
            _currentData.PackageMachine.TodaySuccessCount = 0;
            _currentData.PackageMachine.TodayFailCount = 0;

            // 扫码枪
            _currentData.Scanner.TodayScanCount = 0;
            _currentData.Scanner.TodaySuccessCount = 0;
            _currentData.Scanner.TodayFailCount = 0;

            // NG RFID
            _currentData.NgRfid.TodayNgCount = 0;
            _currentData.NgRfid.TodaySuccessCount = 0;
            _currentData.NgRfid.TodayFailCount = 0;
        }
    }

    /// <summary>
    /// 启动自动保存
    /// </summary>
    private void StartAutoSave()
    {
        _autoSaveTimer = new System.Timers.Timer(30000); // 30秒
        _autoSaveTimer.Elapsed += (s, e) =>
        {
            CheckAndResetIfNewDay();
            SaveData();
        };
        _autoSaveTimer.Start();
    }

    /// <summary>
    /// 停止服务
    /// </summary>
    public void Stop()
    {
        _autoSaveTimer?.Stop();
        _autoSaveTimer?.Dispose();
        SaveData();
        _logger.Info("统计数据服务已停止");
    }

    #region 分流线统计

    public FlowLineStats GetFlowLineStats()
    {
        lock (_lock)
        {
            return _currentData.FlowLine;
        }
    }

    public void UpdateFlowLineStats(Action<FlowLineStats> updateAction)
    {
        lock (_lock)
        {
            updateAction(_currentData.FlowLine);
        }
    }

    #endregion

    #region 收包机统计

    public PackageMachineStats GetPackageMachineStats()
    {
        lock (_lock)
        {
            return _currentData.PackageMachine;
        }
    }

    public void UpdatePackageMachineStats(Action<PackageMachineStats> updateAction)
    {
        lock (_lock)
        {
            updateAction(_currentData.PackageMachine);
        }
    }

    #endregion

    #region 扫码枪统计

    public ScannerStats GetScannerStats()
    {
        lock (_lock)
        {
            return _currentData.Scanner;
        }
    }

    public void UpdateScannerStats(Action<ScannerStats> updateAction)
    {
        lock (_lock)
        {
            updateAction(_currentData.Scanner);
        }
    }

    #endregion

    #region NG RFID统计

    public NgRfidStats GetNgRfidStats()
    {
        lock (_lock)
        {
            return _currentData.NgRfid;
        }
    }

    public void UpdateNgRfidStats(Action<NgRfidStats> updateAction)
    {
        lock (_lock)
        {
            updateAction(_currentData.NgRfid);
        }
    }

    #endregion

    #region 完全重置

    /// <summary>
    /// 完全重置所有统计（包括索引）
    /// </summary>
    public void ResetAllStats()
    {
        lock (_lock)
        {
            _currentData = new StatisticsData();
            SaveData();
            _logger.Info("所有统计数据已重置");
        }
    }

    #endregion
}
