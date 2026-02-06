using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DiskSortMachine.APP.Config;
using DiskSortMachine.APP.Models;
using DiskSortMachine.APP.Models.Enums;
using DiskSortMachine.APP.Models.Localization;
using DiskSortMachine.APP.Services.Localization;
using DiskSortMachine.APP.ViewModels.Base;
using INET.Tools;
using System.Collections.ObjectModel;
using DiskSortMachine.APP.Services;
using DiskSortMachine.APP.Services.Business;
using DiskSortMachine.APP.Services.Communication;
using ZC.IOC;

namespace DiskSortMachine.APP.Views.AA_Main;

/// <summary>
/// 分流线数据Tab - 显示分流记录和统计
/// </summary>
public partial class FlowLineViewModel : LocalizableViewModel
{
    private readonly AppLogger _logger;
    private readonly FlowControlService _flowControl;
    private readonly Station3Service _station3;
    private readonly WePlcService _wePlcService;
    private readonly StatisticsService _statisticsService;

    // 累计索引计数器（不会在清除记录时重置）
    private int _flowRecordIndex = 0;

    #region 可观察属性

    [ObservableProperty]
    private string _wePlcStatus = "未连接";

    [ObservableProperty]
    private int _todayFlowCount = 0;

    [ObservableProperty]
    private int _station1Count = 0;

    [ObservableProperty]
    private int _station2Count = 0;

    [ObservableProperty]
    private int _station3Count = 0;

    #endregion

    #region 集合属性

    /// <summary>
    /// 分流记录
    /// </summary>
    public ObservableCollection<FlowRecord> FlowRecords { get; } = new();

    /// <summary>
    /// 日志记录
    /// </summary>
    public ObservableCollection<LogRecord> LogRecords { get; } = new();

    #endregion

    public FlowLineViewModel() : base(null!)
    {
        // 设计时构造函数
    }

    public FlowLineViewModel(
        [Inject(Name = "@FlowLine")] AppLogger logger,
        FlowControlService flowControl,
        Station3Service station3,
        WePlcService wePlcService,
        StatisticsService statisticsService,
        LocalizationService localization) : base(localization)
    {
        _logger = logger;
        _flowControl = flowControl;
        _station3 = station3;
        _wePlcService = wePlcService;
        _statisticsService = statisticsService;

        try
        {
            _logger.Info($"FlowLineViewModel构造函数开始，线程ID: {Thread.CurrentThread.ManagedThreadId}");
            LoadPersistedData();
            SubscribeEvents();
            Initialize();
            _logger.Info("FlowLineViewModel构造函数完成");
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "FlowLineViewModel构造函数失败");
            throw;
        }
    }

    private void Initialize()
    {
        AddLog("分流线数据界面初始化完成", LogLevel.Info);
    }

    /// <summary>
    /// 加载持久化数据
    /// </summary>
    private void LoadPersistedData()
    {
        var stats = _statisticsService.GetFlowLineStats();
        TodayFlowCount = stats.TodayTotalCount;
        Station1Count = stats.TodayLeftCount;
        Station2Count = stats.TodayRightCount;
        Station3Count = stats.TodayStraightCount;
        _flowRecordIndex = stats.FlowRecordIndex;

        _logger.Info($"加载分流线统计数据：总数={TodayFlowCount}, 工位1={Station1Count}, 工位2={Station2Count}, 工位3={Station3Count}, 索引={_flowRecordIndex}");
    }

    private void SubscribeEvents()
    {
        try
        {
            _logger.Debug($"SubscribeEvents开始，线程ID: {Thread.CurrentThread.ManagedThreadId}");
            
            // 订阅分流控制事件
            _flowControl.FlowCompleted += OnFlowCompleted;

            // 订阅工位三事件
            _station3.Station3Completed += OnStation3Completed;

            // PLC状态变化（必须在UI线程上更新）
            _wePlcService.PropertyChanged += (s, e) =>
            {
                if (e.PropertyName == nameof(_wePlcService.IsConnected))
                {
                    _logger.Debug($"WePLC状态变化事件触发，线程ID: {Thread.CurrentThread.ManagedThreadId}");
                    UpdateWePlcStatus();
                }
            };
            
            // 初始化状态
            UpdateWePlcStatus();
            
            // 启动定时器，每秒轮询一次状态（确保状态同步）
            var statusTimer = new System.Timers.Timer(1000);
            statusTimer.Elapsed += (s, e) => UpdateWePlcStatus();
            statusTimer.Start();
            
            _logger.Debug("SubscribeEvents完成");
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "SubscribeEvents失败");
            throw;
        }
    }
    
    /// <summary>
    /// 更新WePLC连接状态
    /// </summary>
    private void UpdateWePlcStatus()
    {
        Avalonia.Threading.Dispatcher.UIThread.Post(() =>
        {
            try
            {
                WePlcStatus = _wePlcService.IsConnected 
                    ? GetString(TranslationKeys.Status.Connected) 
                    : GetString(TranslationKeys.Status.Disconnected);
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "更新WePLC状态失败");
            }
        });
    }

    public void UnsubscribeEvents()
    {
        _flowControl.FlowCompleted -= OnFlowCompleted;
        _station3.Station3Completed -= OnStation3Completed;
    }

    /// <summary>
    /// 语言切换时更新状态文本
    /// </summary>
    protected override void OnLanguageChanged(object? sender, LanguageChangedEventArgs e)
    {
        base.OnLanguageChanged(sender, e);
        UpdateWePlcStatus();
    }

    private void OnFlowCompleted(object? sender, FlowCompletedEventArgs e)
    {
        // 必须在UI线程上更新ObservableProperty
        Avalonia.Threading.Dispatcher.UIThread.Post(() =>
        {
            TodayFlowCount++;

            if (e.Station == WorkStationType.Station1)
                Station1Count++;
            else if (e.Station == WorkStationType.Station2)
                Station2Count++;

            // 更新持久化数据
            _statisticsService.UpdateFlowLineStats(stats =>
            {
                stats.TodayTotalCount = TodayFlowCount;
                stats.TodayLeftCount = Station1Count;
                stats.TodayRightCount = Station2Count;
                stats.TodayStraightCount = Station3Count;
                stats.FlowRecordIndex = _flowRecordIndex;
            });
        });

        AddLog($"{e.Station}分流: {e.Direction}, Bin: {e.GearNumber}", LogLevel.Info);

        AddFlowRecord(new FlowRecord
        {
            Timestamp = e.Timestamp,
            Station = e.Station.ToString(),
            GearNumber = e.GearNumber,
            DeviceId = e.DeviceId,
            Quantity = e.Quantity,
            Direction = e.Direction.ToString()
        });
    }

    private void OnStation3Completed(object? sender, Station3CompletedEventArgs e)
    {
        // 必须在UI线程上更新ObservableProperty
        Avalonia.Threading.Dispatcher.UIThread.Post(() =>
        {
            TodayFlowCount++;
            Station3Count++;

            // 更新持久化数据
            _statisticsService.UpdateFlowLineStats(stats =>
            {
                stats.TodayTotalCount = TodayFlowCount;
                stats.TodayLeftCount = Station1Count;
                stats.TodayRightCount = Station2Count;
                stats.TodayStraightCount = Station3Count;
                stats.FlowRecordIndex = _flowRecordIndex;
            });
        });

        var signal = e.ControlSignal == 1 ? "直流" : "侧流";
        AddLog($"工位三位置{e.Position}: {signal}, Bin: {e.GearNumber}", LogLevel.Info);

        AddFlowRecord(new FlowRecord
        {
            Timestamp = e.Timestamp,
            Station = $"工位三位置{e.Position}",
            GearNumber = e.GearNumber,
            DeviceId = e.DeviceId,
            Quantity = e.Quantity,
            Direction = signal
        });
    }

    [RelayCommand]
    private void ClearFlowRecords()
    {
        FlowRecords.Clear();
        // 注意：不重置 _flowRecordIndex，保持累计计数
        AddLog("清除分流记录", LogLevel.Info);
    }

    [RelayCommand]
    private void ClearLogs()
    {
        LogRecords.Clear();
    }

    [RelayCommand]
    private void ResetStatistics()
    {
        TodayFlowCount = 0;
        Station1Count = 0;
        Station2Count = 0;
        Station3Count = 0;
        _flowRecordIndex = 0; // 重置统计时才重置索引

        // 更新持久化数据
        _statisticsService.UpdateFlowLineStats(stats =>
        {
            stats.TodayTotalCount = 0;
            stats.TodayLeftCount = 0;
            stats.TodayRightCount = 0;
            stats.TodayStraightCount = 0;
            stats.FlowRecordIndex = 0;
        });

        AddLog("重置统计数据", LogLevel.Info);
    }

    private void AddFlowRecord(FlowRecord record)
    {
        Avalonia.Threading.Dispatcher.UIThread.Post(() =>
        {
            // 递增索引并赋值
            record.Index = ++_flowRecordIndex;
            
            FlowRecords.Insert(0, record);
            while (FlowRecords.Count > 100)
            {
                FlowRecords.RemoveAt(FlowRecords.Count - 1);
            }
        });
    }

    private void AddLog(string message, LogLevel level)
    {
        Avalonia.Threading.Dispatcher.UIThread.Post(() =>
        {
            LogRecords.Insert(0, new LogRecord
            {
                Timestamp = DateTime.Now,
                Level = level,
                Message = message
            });
            while (LogRecords.Count > 200)
            {
                LogRecords.RemoveAt(LogRecords.Count - 1);
            }
        });
    }
}

/// <summary>
/// 分流记录
/// </summary>
public class FlowRecord
{
    public int Index { get; set; }
    public DateTime Timestamp { get; set; }
    public string Station { get; set; } = string.Empty;
    public byte GearNumber { get; set; }
    public string DeviceId { get; set; } = string.Empty;
    public byte Quantity { get; set; }
    public string Direction { get; set; } = string.Empty;
}

/// <summary>
/// 日志记录
/// </summary>
public class LogRecord
{
    public DateTime Timestamp { get; set; }
    public LogLevel Level { get; set; }
    public string Message { get; set; } = string.Empty;
}

/// <summary>
/// 日志级别
/// </summary>
public enum LogLevel
{
    Info,
    Success,
    Warning,
    Error
}
