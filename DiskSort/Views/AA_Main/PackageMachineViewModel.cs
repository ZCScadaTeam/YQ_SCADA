using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DiskSortMachine.APP.Models;
using DiskSortMachine.APP.Models.Localization;
using DiskSortMachine.APP.Services.Localization;
using DiskSortMachine.APP.ViewModels.Base;
using DiskSortMachine.APP.Serives.MES;
using INET.Tools;
using System.Collections.ObjectModel;
using DiskSortMachine.APP.Services;
using DiskSortMachine.APP.Services.Business;
using DiskSortMachine.APP.Services.Communication;
using DiskSortMachine.APP.Services.MES;
using ZC.IOC;

namespace DiskSortMachine.APP.Views.AA_Main;

/// <summary>
/// 收包机Tab - 显示包裹处理和MES交互
/// </summary>
public partial class PackageMachineViewModel : LocalizableViewModel
{
    private readonly AppLogger _logger;
    private readonly AutoPlcMesPrintService _autoPlcMesPrint;
    private readonly AutoPlcService _autoPlcService;
    private readonly MesPrintService _mesPrint;
    private readonly MesInterceptionService _mesInterception;
    private readonly StatisticsService _statisticsService;

    // 累计索引计数器（不会在清除记录时重置）
    private int _mesRecordIndex = 0;

    #region 可观察属性

    [ObservableProperty]
    private string _autoPlcStatus = "未连接";

    [ObservableProperty]
    private int _todayProcessedCount = 0;

    [ObservableProperty]
    private int _todaySuccessCount = 0;

    [ObservableProperty]
    private int _todayFailCount = 0;

    [ObservableProperty]
    private string _currentPackageBarcode = "-";

    [ObservableProperty]
    private string _currentPackageBin = "-";

    [ObservableProperty]
    private string _currentPackageQuantity = "-";

    #endregion

    #region 集合属性

    /// <summary>
    /// MES记录
    /// </summary>
    public ObservableCollection<MesRecord> MesRecords { get; } = new();

    /// <summary>
    /// 日志记录
    /// </summary>
    public ObservableCollection<LogRecord> LogRecords { get; } = new();

    #endregion

    public PackageMachineViewModel() : base(null!)
    {
        // 设计时构造函数
    }

    public PackageMachineViewModel(
        [Inject(Name = "@PackageMachine")] AppLogger logger,
        AutoPlcMesPrintService autoPlcMesPrint,
        AutoPlcService autoPlcService,
        MesPrintService mesPrint,
        MesInterceptionService mesInterception,
        StatisticsService statisticsService,
        LocalizationService localization) : base(localization)
    {
        _logger = logger;
        _autoPlcMesPrint = autoPlcMesPrint;
        _autoPlcService = autoPlcService;
        _mesPrint = mesPrint;
        _mesInterception = mesInterception;
        _statisticsService = statisticsService;

        try
        {
            _logger.Info($"PackageMachineViewModel构造函数开始，线程ID: {Thread.CurrentThread.ManagedThreadId}");
            LoadPersistedData();
            SubscribeEvents();
            Initialize();
            _logger.Info("PackageMachineViewModel构造函数完成");
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "PackageMachineViewModel构造函数失败");
            throw;
        }
    }

    private void Initialize()
    {
        AddLog("收包机界面初始化完成", LogLevel.Info);
    }

    /// <summary>
    /// 加载持久化数据
    /// </summary>
    private void LoadPersistedData()
    {
        var stats = _statisticsService.GetPackageMachineStats();
        TodayProcessedCount = stats.TodayProcessedCount;
        TodaySuccessCount = stats.TodaySuccessCount;
        TodayFailCount = stats.TodayFailCount;
        _mesRecordIndex = stats.MesRecordIndex;

        _logger.Info($"加载收包机统计数据：处理={TodayProcessedCount}, 成功={TodaySuccessCount}, 失败={TodayFailCount}, 索引={_mesRecordIndex}");
    }

    private void SubscribeEvents()
    {
        try
        {
            _logger.Debug($"PackageMachineViewModel.SubscribeEvents开始，线程ID: {Thread.CurrentThread.ManagedThreadId}");
            
            // 包裹处理事件（自动收包机PLC MES打印服务）
            _autoPlcMesPrint.PackageProcessed += OnPackageProcessed;

            // PLC状态变化（必须在UI线程上更新）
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
            
            // 启动定时器，每秒轮询一次状态（确保状态同步）
            var statusTimer = new System.Timers.Timer(1000);
            statusTimer.Elapsed += (s, e) => UpdateAutoPlcStatus();
            statusTimer.Start();
            
            _logger.Debug("PackageMachineViewModel.SubscribeEvents完成");
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "PackageMachineViewModel.SubscribeEvents失败");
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
    /// 语言切换时更新状态文本
    /// </summary>
    protected override void OnLanguageChanged(object? sender, LanguageChangedEventArgs e)
    {
        base.OnLanguageChanged(sender, e);
        UpdateAutoPlcStatus();
    }


    private void OnPackageProcessed(object? sender, PackageInfo package)
    {
        // 必须在UI线程上更新ObservableProperty
        Avalonia.Threading.Dispatcher.UIThread.Post(() =>
        {
            TodayProcessedCount++;
            CurrentPackageBarcode = package.Barcode;
            CurrentPackageBin = package.BinNumber.ToString();
            CurrentPackageQuantity = package.Quantity.ToString();

            // 更新持久化数据
            _statisticsService.UpdatePackageMachineStats(stats =>
            {
                stats.TodayProcessedCount = TodayProcessedCount;
                stats.MesRecordIndex = _mesRecordIndex;
            });
        });

        AddLog($"包裹处理: {package.Barcode}, Bin: {package.BinNumber}, 线别: {package.PipelineName}, 侧边: {package.SideCode}", LogLevel.Info);

        AddMesRecord(new MesRecord
        {
            Timestamp = DateTime.Now,
            Barcode = package.Barcode,
            BinNumber = package.BinNumber.ToString(),
            Quantity = package.Quantity,
            PipelineName = package.PipelineName ?? string.Empty,  // 填充线别
            SideCode = package.SideCode ?? string.Empty,          // 填充侧边
            Status = GetString(TranslationKeys.Messages.Uploaded),
            Message = GetString(TranslationKeys.Messages.UploadSuccess)
        });
    }

    [RelayCommand]
    private void ClearMesRecords()
    {
        MesRecords.Clear();
        // 注意：不重置 _mesRecordIndex，保持累计计数
        AddLog("清除MES记录", LogLevel.Info);
    }

    [RelayCommand]
    private void ClearLogs()
    {
        LogRecords.Clear();
    }

    [RelayCommand]
    private void ResetStatistics()
    {
        TodayProcessedCount = 0;
        TodaySuccessCount = 0;
        TodayFailCount = 0;
        _mesRecordIndex = 0; // 重置统计时才重置索引

        // 更新持久化数据
        _statisticsService.UpdatePackageMachineStats(stats =>
        {
            stats.TodayProcessedCount = 0;
            stats.TodaySuccessCount = 0;
            stats.TodayFailCount = 0;
            stats.MesRecordIndex = 0;
        });

        AddLog("重置统计数据", LogLevel.Info);
    }

    private void AddMesRecord(MesRecord record)
    {
        Avalonia.Threading.Dispatcher.UIThread.Post(() =>
        {
            // 递增索引并赋值
            record.Index = ++_mesRecordIndex;
            
            MesRecords.Insert(0, record);
            while (MesRecords.Count > 100)
            {
                MesRecords.RemoveAt(MesRecords.Count - 1);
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
/// MES记录
/// </summary>
public class MesRecord
{
    public int Index { get; set; }
    public DateTime Timestamp { get; set; }
    public string Barcode { get; set; } = string.Empty;
    public string BinNumber { get; set; } = string.Empty;
    public int Quantity { get; set; }
    public string PipelineName { get; set; } = string.Empty; // 线别
    public string SideCode { get; set; } = string.Empty; // 侧边
    public string Status { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
}
