using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DiskSortMachine.APP.Models.Localization;
using DiskSortMachine.APP.Services;
using DiskSortMachine.APP.Services.Business;
using DiskSortMachine.APP.Services.Communication;
using DiskSortMachine.APP.Services.Localization;
using DiskSortMachine.APP.ViewModels.Base;
using INET.Tools;
using System.Collections.ObjectModel;
using ZC.IOC;

namespace DiskSortMachine.APP.Views.AA_Main;

/// <summary>
/// NG RFID写入Tab - 显示NG RFID写入记录
/// </summary>
public partial class NgRfidViewModel : LocalizableViewModel
{
    private readonly AppLogger _logger;
    private readonly AutoPlcNgRequestService _ngRequestService;
    private readonly AutoPlcService _autoPlcService;
    private readonly RfidService _rfidService;
    private readonly StatisticsService _statisticsService;

    // 累计索引计数器
    private int _ngRecordIndex = 0;

    #region 可观察属性

    [ObservableProperty]
    private string _autoPlcStatus = "未连接";

    [ObservableProperty]
    private string _rfid2Status = "未知";

    [ObservableProperty]
    private int _todayNgCount = 0;

    [ObservableProperty]
    private int _todaySuccessCount = 0;

    [ObservableProperty]
    private int _todayFailCount = 0;

    [ObservableProperty]
    private string _currentGearNumber = "-";

    [ObservableProperty]
    private string _currentQuantity = "-";

    [ObservableProperty]
    private string _currentDeviceId = "-";

    [ObservableProperty]
    private string _currentLineCode = "-";

    #endregion

    #region 集合属性

    /// <summary>
    /// NG RFID写入记录
    /// </summary>
    public ObservableCollection<NgRfidRecord> NgRecords { get; } = new();

    /// <summary>
    /// 日志记录
    /// </summary>
    public ObservableCollection<LogRecord> LogRecords { get; } = new();

    #endregion

    public NgRfidViewModel() : base(null!)
    {
        // 设计时构造函数
    }

    public NgRfidViewModel(
        [Inject(Name = "@NgRfid")] AppLogger logger,
        AutoPlcNgRequestService ngRequestService,
        AutoPlcService autoPlcService,
        RfidService rfidService,
        StatisticsService statisticsService,
        LocalizationService localization) : base(localization)
    {
        _logger = logger;
        _ngRequestService = ngRequestService;
        _autoPlcService = autoPlcService;
        _rfidService = rfidService;
        _statisticsService = statisticsService;

        try
        {
            _logger.Info($"NgRfidViewModel构造函数开始，线程ID: {Thread.CurrentThread.ManagedThreadId}");
            LoadPersistedData();
            SubscribeEvents();
            Initialize();
            _logger.Info("NgRfidViewModel构造函数完成");
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "NgRfidViewModel构造函数失败");
            throw;
        }
    }

    private void Initialize()
    {
        AddLog("NG RFID写入界面初始化完成", LogLevel.Info);
        CheckRfidStatus();
    }

    /// <summary>
    /// 加载持久化数据
    /// </summary>
    private void LoadPersistedData()
    {
        var stats = _statisticsService.GetNgRfidStats();
        TodayNgCount = stats.TodayNgCount;
        TodaySuccessCount = stats.TodaySuccessCount;
        TodayFailCount = stats.TodayFailCount;
        _ngRecordIndex = stats.NgRecordIndex;

        _logger.Info($"加载NG RFID统计数据：总数={TodayNgCount}, 成功={TodaySuccessCount}, 失败={TodayFailCount}, 索引={_ngRecordIndex}");
    }

    private void SubscribeEvents()
    {
        try
        {
            _logger.Debug($"NgRfidViewModel.SubscribeEvents开始，线程ID: {Thread.CurrentThread.ManagedThreadId}");

            // NG写入事件
            _ngRequestService.NgWriteProcessed += OnNgWriteProcessed;

            // PLC状态变化
            _autoPlcService.PropertyChanged += (s, e) =>
            {
                if (e.PropertyName == nameof(_autoPlcService.IsConnected))
                {
                    _logger.Debug($"AutoPLC状态变化事件触发，线程ID: {Thread.CurrentThread.ManagedThreadId}");
                    UpdateAutoPlcStatus();
                }
            };

            // 初始化状态
            UpdateAutoPlcStatus();

            // 启动定时器，每秒轮询一次状态
            var statusTimer = new System.Timers.Timer(1000);
            statusTimer.Elapsed += (s, e) => UpdateAutoPlcStatus();
            statusTimer.Start();

            _logger.Debug("NgRfidViewModel.SubscribeEvents完成");
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "NgRfidViewModel.SubscribeEvents失败");
            throw;
        }
    }

    /// <summary>
    /// 更新AutoPLC连接状态
    /// </summary>
    private void UpdateAutoPlcStatus()
    {
        Avalonia.Threading.Dispatcher.UIThread.Post(() =>
        {
            try
            {
                AutoPlcStatus = _autoPlcService.IsConnected 
                    ? GetString(TranslationKeys.Status.Connected) 
                    : GetString(TranslationKeys.Status.Disconnected);
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "更新AutoPLC状态失败");
            }
        });
    }

    /// <summary>
    /// 检查RFID2状态
    /// </summary>
    private void CheckRfidStatus()
    {
        try
        {
            Rfid2Status = GetString(TranslationKeys.Messages.Ready);
            AddLog("RFID2状态检查完成", LogLevel.Info);
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "检查RFID2状态失败");
            AddLog($"检查RFID2状态失败: {ex.Message}", LogLevel.Error);
        }
    }

    /// <summary>
    /// 语言切换时更新状态文本
    /// </summary>
    protected override void OnLanguageChanged(object? sender, LanguageChangedEventArgs e)
    {
        base.OnLanguageChanged(sender, e);
        UpdateAutoPlcStatus();
        CheckRfidStatus();
    }

    private void OnNgWriteProcessed(object? sender, NgWriteEventArgs e)
    {
        // 必须在UI线程上更新ObservableProperty
        Avalonia.Threading.Dispatcher.UIThread.Post(() =>
        {
            TodayNgCount++;
            if (e.Success)
            {
                TodaySuccessCount++;
            }
            else
            {
                TodayFailCount++;
            }

            CurrentGearNumber = e.GearNumber.ToString();
            CurrentQuantity = e.Quantity.ToString();
            CurrentDeviceId = e.DeviceId;
            CurrentLineCode = e.LineCode;

            // 更新持久化数据
            _statisticsService.UpdateNgRfidStats(stats =>
            {
                stats.TodayNgCount = TodayNgCount;
                stats.TodaySuccessCount = TodaySuccessCount;
                stats.TodayFailCount = TodayFailCount;
                stats.NgRecordIndex = _ngRecordIndex;
            });
        });

        AddLog($"NG写入: 档位号={e.GearNumber}, 设备ID={e.DeviceId}, 结果={(e.Success ? "成功" : "失败")}", 
            e.Success ? LogLevel.Success : LogLevel.Error);

        AddNgRecord(new NgRfidRecord
        {
            Timestamp = DateTime.Now,
            GearNumber = e.GearNumber,
            Quantity = e.Quantity,
            DeviceId = e.DeviceId,
            LineCode = e.LineCode,
            Status = e.Success 
                ? GetString(TranslationKeys.Common.Success) 
                : GetString(TranslationKeys.Messages.WriteFailed),
            Message = e.Message ?? (e.Success 
                ? GetString(TranslationKeys.Messages.WriteSuccess) 
                : GetString(TranslationKeys.Messages.WriteFailed))
        });
    }

    [RelayCommand]
    private void ClearNgRecords()
    {
        NgRecords.Clear();
        AddLog("清除NG记录", LogLevel.Info);
    }

    [RelayCommand]
    private void ClearLogs()
    {
        LogRecords.Clear();
    }

    [RelayCommand]
    private void ResetStatistics()
    {
        TodayNgCount = 0;
        TodaySuccessCount = 0;
        TodayFailCount = 0;
        _ngRecordIndex = 0;

        // 更新持久化数据
        _statisticsService.UpdateNgRfidStats(stats =>
        {
            stats.TodayNgCount = 0;
            stats.TodaySuccessCount = 0;
            stats.TodayFailCount = 0;
            stats.NgRecordIndex = 0;
        });

        AddLog("重置统计数据", LogLevel.Info);
    }

    private void AddNgRecord(NgRfidRecord record)
    {
        Avalonia.Threading.Dispatcher.UIThread.Post(() =>
        {
            record.Index = ++_ngRecordIndex;

            NgRecords.Insert(0, record);
            while (NgRecords.Count > 100)
            {
                NgRecords.RemoveAt(NgRecords.Count - 1);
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
/// NG RFID写入记录
/// </summary>
public class NgRfidRecord
{
    public int Index { get; set; }
    public DateTime Timestamp { get; set; }
    public byte GearNumber { get; set; }
    public byte Quantity { get; set; }
    public string DeviceId { get; set; } = string.Empty;
    public string LineCode { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
}
