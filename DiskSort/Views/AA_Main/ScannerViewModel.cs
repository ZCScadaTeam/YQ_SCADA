using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DiskSortMachine.APP.Models;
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
/// 扫码枪Tab - 显示扫码记录和统计
/// </summary>
public partial class ScannerViewModel : LocalizableViewModel
{
    private readonly AppLogger _logger;
    private readonly AutoPlcMesPrintService _autoPlcMesPrint;
    private readonly ScannerService _scannerService;
    private readonly StatisticsService _statisticsService;

    // 累计索引计数器（不会在清除记录时重置）
    private int _scanRecordIndex = 0;

    #region 可观察属性

    [ObservableProperty]
    private string _scannerStatus = "未连接";

    [ObservableProperty]
    private int _todayScanCount = 0;

    [ObservableProperty]
    private int _todaySuccessCount = 0;

    [ObservableProperty]
    private int _todayFailCount = 0;

    [ObservableProperty]
    private string _lastScanData = "-";

    [ObservableProperty]
    private string _lastScanTime = "-";

    #endregion

    #region 集合属性

    /// <summary>
    /// 扫码记录
    /// </summary>
    public ObservableCollection<ScanRecord> ScanRecords { get; } = new();

    /// <summary>
    /// 日志记录
    /// </summary>
    public ObservableCollection<LogRecord> LogRecords { get; } = new();

    #endregion

    public ScannerViewModel() : base(null!)
    {
        // 设计时构造函数
    }

    public ScannerViewModel(
        [Inject(Name = "@Scanner")] AppLogger logger,
        AutoPlcMesPrintService autoPlcMesPrint,
        ScannerService scannerService,
        StatisticsService statisticsService,
        LocalizationService localization) : base(localization)
    {
        _logger = logger;
        _autoPlcMesPrint = autoPlcMesPrint;
        _scannerService = scannerService;
        _statisticsService = statisticsService;

        try
        {
            _logger.Info($"ScannerViewModel构造函数开始，线程ID: {Thread.CurrentThread.ManagedThreadId}");
            LoadPersistedData();
            SubscribeEvents();
            Initialize();
            _logger.Info("ScannerViewModel构造函数完成");
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "ScannerViewModel构造函数失败");
            throw;
        }
    }

    private void Initialize()
    {
        AddLog("扫码枪界面初始化完成", LogLevel.Info);
    }

    /// <summary>
    /// 加载持久化数据
    /// </summary>
    private void LoadPersistedData()
    {
        var stats = _statisticsService.GetScannerStats();
        TodayScanCount = stats.TodayScanCount;
        TodaySuccessCount = stats.TodaySuccessCount;
        TodayFailCount = stats.TodayFailCount;
        _scanRecordIndex = stats.ScanRecordIndex;

        _logger.Info($"加载扫码枪统计数据：扫码={TodayScanCount}, 成功={TodaySuccessCount}, 失败={TodayFailCount}, 索引={_scanRecordIndex}");
    }

    private void SubscribeEvents()
    {
        try
        {
            _logger.Debug($"ScannerViewModel.SubscribeEvents开始，线程ID: {Thread.CurrentThread.ManagedThreadId}");
            
            // 扫码完成事件（自动收包机PLC MES打印服务）
            _autoPlcMesPrint.ScanCompleted += OnScanCompleted;

            // 扫码器连接状态变化（必须在UI线程上更新）
            _scannerService.ConnectionStateChanged += (s, connected) =>
            {
                _logger.Debug($"Scanner状态变化事件触发，线程ID: {Thread.CurrentThread.ManagedThreadId}");
                Avalonia.Threading.Dispatcher.UIThread.Post(() =>
                {
                    _logger.Debug($"在UI线程更新Scanner状态，线程ID: {Thread.CurrentThread.ManagedThreadId}");
                    ScannerStatus = connected 
                        ? GetString(TranslationKeys.Status.Connected) 
                        : GetString(TranslationKeys.Status.Disconnected);
                });
            };
            
            // 初始化状态（必须在UI线程上）
            _logger.Debug("准备初始化Scanner状态");
            Avalonia.Threading.Dispatcher.UIThread.Post(() =>
            {
                _logger.Debug($"在UI线程初始化Scanner状态，线程ID: {Thread.CurrentThread.ManagedThreadId}");
                ScannerStatus = _scannerService.IsConnected 
                    ? GetString(TranslationKeys.Status.Connected) 
                    : GetString(TranslationKeys.Status.Disconnected);
            });
            
            _logger.Debug("ScannerViewModel.SubscribeEvents完成");
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "ScannerViewModel.SubscribeEvents失败");
            throw;
        }
    }

    private void OnScanCompleted(object? sender, ScanResult result)
    {
        // 必须在UI线程上更新ObservableProperty
        Avalonia.Threading.Dispatcher.UIThread.Post(() =>
        {
            TodayScanCount++;
            LastScanTime = DateTime.Now.ToString("HH:mm:ss");

            if (result.Success)
            {
                TodaySuccessCount++;
                LastScanData = result.Data ?? "-";
            }
            else
            {
                TodayFailCount++;
                LastScanData = GetString(TranslationKeys.Messages.ScanFailed);
            }

            // 更新持久化数据
            _statisticsService.UpdateScannerStats(stats =>
            {
                stats.TodayScanCount = TodayScanCount;
                stats.TodaySuccessCount = TodaySuccessCount;
                stats.TodayFailCount = TodayFailCount;
                stats.ScanRecordIndex = _scanRecordIndex;
            });
        });

        if (result.Success)
        {
            AddLog($"扫码成功: {result.Data}", LogLevel.Success);
        }
        else
        {
            AddLog($"扫码失败: {result.ErrorMessage}", LogLevel.Error);
        }

        AddScanRecord(new ScanRecord
        {
            Timestamp = DateTime.Now,
            Barcode = result.Data ?? "-",
            Success = result.Success,
            Message = result.Success 
                ? GetString(TranslationKeys.Messages.ScanSuccess) 
                : result.ErrorMessage ?? GetString(TranslationKeys.Messages.ScanFailed)
        });
    }

    /// <summary>
    /// 语言切换时更新状态文本
    /// </summary>
    protected override void OnLanguageChanged(object? sender, LanguageChangedEventArgs e)
    {
        base.OnLanguageChanged(sender, e);
        
        // 更新扫码器状态
        Avalonia.Threading.Dispatcher.UIThread.Post(() =>
        {
            ScannerStatus = _scannerService.IsConnected 
                ? GetString(TranslationKeys.Status.Connected) 
                : GetString(TranslationKeys.Status.Disconnected);
        });
    }

    [RelayCommand]
    private void ClearScanRecords()
    {
        ScanRecords.Clear();
        // 注意：不重置 _scanRecordIndex，保持累计计数
        AddLog("清除扫码记录", LogLevel.Info);
    }

    [RelayCommand]
    private void ClearLogs()
    {
        LogRecords.Clear();
    }

    [RelayCommand]
    private void ResetStatistics()
    {
        TodayScanCount = 0;
        TodaySuccessCount = 0;
        TodayFailCount = 0;
        _scanRecordIndex = 0; // 重置统计时才重置索引

        // 更新持久化数据
        _statisticsService.UpdateScannerStats(stats =>
        {
            stats.TodayScanCount = 0;
            stats.TodaySuccessCount = 0;
            stats.TodayFailCount = 0;
            stats.ScanRecordIndex = 0;
        });

        AddLog("重置统计数据", LogLevel.Info);
    }

    private void AddScanRecord(ScanRecord record)
    {
        Avalonia.Threading.Dispatcher.UIThread.Post(() =>
        {
            // 递增索引并赋值
            record.Index = ++_scanRecordIndex;
            
            ScanRecords.Insert(0, record);
            while (ScanRecords.Count > 100)
            {
                ScanRecords.RemoveAt(ScanRecords.Count - 1);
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
/// 扫码记录
/// </summary>
public class ScanRecord
{
    public int Index { get; set; }
    public DateTime Timestamp { get; set; }
    public string Barcode { get; set; } = string.Empty;
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
}
