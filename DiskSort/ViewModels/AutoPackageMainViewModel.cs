using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DiskSortMachine.APP.Config;
using DiskSortMachine.APP.Models;
using DiskSortMachine.APP.Models.Enums;
using INET.Tools;
using System.Collections.ObjectModel;
using DiskSortMachine.APP.Services.Business;
using DiskSortMachine.APP.Services.Communication;
using ZC.IOC;

namespace DiskSortMachine.APP.ViewModels;

/// <summary>
/// 自动收包机主界面ViewModel
/// </summary>
public partial class AutoPackageMainViewModel : ObservableObject
{
    private readonly AppLogger _logger;
    private readonly AutoPackageAppConfig _config;
    private readonly AutoPlcMesPrintService _autoPlcMesPrint;
    private readonly FlowControlService _flowControl;
    private readonly Station3Service _station3;
    private readonly AutoPlcService _autoPlcService;
    private readonly WePlcService _wePlcService;

    #region 可观察属性

    [ObservableProperty]
    private string _statusText = "系统初始化中...";

    [ObservableProperty]
    private string _autoPlcStatus = "未连接";

    [ObservableProperty]
    private string _wePlcStatus = "未连接";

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
    /// 分流记录
    /// </summary>
    public ObservableCollection<FlowRecord> FlowRecords { get; } = new();

    /// <summary>
    /// MES记录
    /// </summary>
    public ObservableCollection<MesRecord> MesRecords { get; } = new();

    /// <summary>
    /// 扫码记录
    /// </summary>
    public ObservableCollection<ScanRecord> ScanRecords { get; } = new();

    /// <summary>
    /// 日志记录
    /// </summary>
    public ObservableCollection<LogRecord> LogRecords { get; } = new();

    #endregion

    public AutoPackageMainViewModel(
        [Inject(Name = "@Main")] AppLogger logger,
        AutoPackageAppConfig config,
        AutoPlcMesPrintService autoPlcMesPrint,
        FlowControlService flowControl,
        Station3Service station3,
        AutoPlcService autoPlcService,
        WePlcService wePlcService)
    {
        _logger = logger;
        _config = config;
        _autoPlcMesPrint = autoPlcMesPrint;
        _flowControl = flowControl;
        _station3 = station3;
        _autoPlcService = autoPlcService;
        _wePlcService = wePlcService;

        try
        {
            _logger.Info($"AutoPackageMainViewModel构造函数开始，线程ID: {Thread.CurrentThread.ManagedThreadId}");
            
            // 订阅事件
            SubscribeEvents();

            // 初始化
            Initialize();
            
            _logger.Info("AutoPackageMainViewModel构造函数完成");
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "AutoPackageMainViewModel构造函数失败");
            throw;
        }
    }

    /// <summary>
    /// 初始化
    /// </summary>
    private void Initialize()
    {
        StatusText = "系统就绪";
        AddLog("系统初始化完成", LogLevel.Info);
    }

    /// <summary>
    /// 订阅服务事件
    /// </summary>
    private void SubscribeEvents()
    {
        try
        {
            _logger.Debug($"AutoPackageMainViewModel.SubscribeEvents开始，线程ID: {Thread.CurrentThread.ManagedThreadId}");
            
            // 包裹处理事件（自动收包机PLC MES打印服务）
            _autoPlcMesPrint.PackageProcessed += OnPackageProcessed;
            _autoPlcMesPrint.ScanCompleted += OnScanCompleted;

            // 分流控制事件
            _flowControl.FlowCompleted += OnFlowCompleted;

            // 工位三事件
            _station3.Station3Completed += OnStation3Completed;

            // PLC状态变化（必须在UI线程上更新）
            _autoPlcService.PropertyChanged += (s, e) =>
            {
                if (e.PropertyName == nameof(_autoPlcService.IsConnected))
                {
                    _logger.Debug($"AutoPLC状态变化事件触发(Main)，线程ID: {Thread.CurrentThread.ManagedThreadId}");
                    Avalonia.Threading.Dispatcher.UIThread.Post(() =>
                    {
                        _logger.Debug($"在UI线程更新AutoPLC状态(Main)，线程ID: {Thread.CurrentThread.ManagedThreadId}");
                        AutoPlcStatus = _autoPlcService.IsConnected ? "已连接" : "未连接";
                    });
                }
            };

            _wePlcService.PropertyChanged += (s, e) =>
            {
                if (e.PropertyName == nameof(_wePlcService.IsConnected))
                {
                    _logger.Debug($"WePLC状态变化事件触发(Main)，线程ID: {Thread.CurrentThread.ManagedThreadId}");
                    Avalonia.Threading.Dispatcher.UIThread.Post(() =>
                    {
                        _logger.Debug($"在UI线程更新WePLC状态(Main)，线程ID: {Thread.CurrentThread.ManagedThreadId}");
                        WePlcStatus = _wePlcService.IsConnected ? "已连接" : "未连接";
                    });
                }
            };
            
            // 初始化状态（必须在UI线程上）
            _logger.Debug("准备初始化PLC状态(Main)");
            Avalonia.Threading.Dispatcher.UIThread.Post(() =>
            {
                _logger.Debug($"在UI线程初始化PLC状态(Main)，线程ID: {Thread.CurrentThread.ManagedThreadId}");
                AutoPlcStatus = _autoPlcService.IsConnected ? "已连接" : "未连接";
                WePlcStatus = _wePlcService.IsConnected ? "已连接" : "未连接";
            });
            
            _logger.Debug("AutoPackageMainViewModel.SubscribeEvents完成");
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "AutoPackageMainViewModel.SubscribeEvents失败");
            throw;
        }
    }

    #region 事件处理

    /// <summary>
    /// 包裹处理完成
    /// </summary>
    private void OnPackageProcessed(object? sender, PackageInfo package)
    {
        // 必须在UI线程上更新ObservableProperty
        Avalonia.Threading.Dispatcher.UIThread.Post(() =>
        {
            TodayProcessedCount++;
            CurrentPackageBarcode = package.Barcode;
            CurrentPackageBin = package.BinNumber.ToString();
            CurrentPackageQuantity = package.Quantity.ToString();
        });

        AddLog($"包裹处理: {package.Barcode}, Bin: {package.BinNumber}", LogLevel.Info);

        // 添加到MES记录
        AddMesRecord(new MesRecord
        {
            Timestamp = DateTime.Now,
            Barcode = package.Barcode,
            BinNumber = package.BinNumber.ToString(),
            Quantity = package.Quantity,
            Status = "已上传",
            Message = "MES上传成功"
        });
    }

    /// <summary>
    /// 扫码完成
    /// </summary>
    private void OnScanCompleted(object? sender, ScanResult result)
    {
        // 必须在UI线程上更新ObservableProperty
        Avalonia.Threading.Dispatcher.UIThread.Post(() =>
        {
            if (result.Success)
            {
                TodaySuccessCount++;
            }
            else
            {
                TodayFailCount++;
            }
        });

        if (result.Success)
        {
            AddLog($"扫码成功: {result.Data}", LogLevel.Success);
        }
        else
        {
            AddLog($"扫码失败: {result.ErrorMessage}", LogLevel.Error);
        }

        // 添加到扫码记录
        AddScanRecord(new ScanRecord
        {
            Timestamp = DateTime.Now,
            Barcode = result.Data ?? "-",
            Success = result.Success,
            Message = result.Success ? "扫码成功" : result.ErrorMessage ?? "扫码失败"
        });
    }

    /// <summary>
    /// 分流完成
    /// </summary>
    private void OnFlowCompleted(object? sender, FlowCompletedEventArgs e)
    {
        AddLog($"{e.Station}分流: {e.Direction}, Bin: {e.GearNumber}", LogLevel.Info);

        // 添加到分流记录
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

    /// <summary>
    /// 工位三完成
    /// </summary>
    private void OnStation3Completed(object? sender, Station3CompletedEventArgs e)
    {
        var signal = e.ControlSignal == 1 ? "直流" : "侧流";
        AddLog($"工位三位置{e.Position}: {signal}, Bin: {e.GearNumber}", LogLevel.Info);

        // 添加到分流记录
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

    #endregion

    #region 命令
    [RelayCommand]
    private void ClearFlowRecords()
    {
        FlowRecords.Clear();
        AddLog("清除分流记录", LogLevel.Info);
    }

    [RelayCommand]
    private void ClearMesRecords()
    {
        MesRecords.Clear();
        AddLog("清除MES记录", LogLevel.Info);
    }

    [RelayCommand]
    private void ClearScanRecords()
    {
        ScanRecords.Clear();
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
        TodayProcessedCount = 0;
        TodaySuccessCount = 0;
        TodayFailCount = 0;
        AddLog("重置统计数据", LogLevel.Info);
    }

    #endregion

    #region 辅助方法

    /// <summary>
    /// 添加分流记录
    /// </summary>
    private void AddFlowRecord(FlowRecord record)
    {
        Avalonia.Threading.Dispatcher.UIThread.Post(() =>
        {
            FlowRecords.Insert(0, record);
            
            // 限制记录数量
            while (FlowRecords.Count > 100)
            {
                FlowRecords.RemoveAt(FlowRecords.Count - 1);
            }
        });
    }

    /// <summary>
    /// 添加MES记录
    /// </summary>
    private void AddMesRecord(MesRecord record)
    {
        Avalonia.Threading.Dispatcher.UIThread.Post(() =>
        {
            MesRecords.Insert(0, record);
            
            // 限制记录数量
            while (MesRecords.Count > 100)
            {
                MesRecords.RemoveAt(MesRecords.Count - 1);
            }
        });
    }

    /// <summary>
    /// 添加扫码记录
    /// </summary>
    private void AddScanRecord(ScanRecord record)
    {
        Avalonia.Threading.Dispatcher.UIThread.Post(() =>
        {
            ScanRecords.Insert(0, record);
            
            // 限制记录数量
            while (ScanRecords.Count > 100)
            {
                ScanRecords.RemoveAt(ScanRecords.Count - 1);
            }
        });
    }

    /// <summary>
    /// 添加日志
    /// </summary>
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
            
            // 限制记录数量
            while (LogRecords.Count > 200)
            {
                LogRecords.RemoveAt(LogRecords.Count - 1);
            }
        });
    }

    #endregion
}

#region 记录模型

/// <summary>
/// 分流记录
/// </summary>
public class FlowRecord
{
    public DateTime Timestamp { get; set; }
    public string Station { get; set; } = string.Empty;
    public byte GearNumber { get; set; }
    public string DeviceId { get; set; } = string.Empty;
    public byte Quantity { get; set; }
    public string Direction { get; set; } = string.Empty;
}

/// <summary>
/// MES记录
/// </summary>
public class MesRecord
{
    public DateTime Timestamp { get; set; }
    public string Barcode { get; set; } = string.Empty;
    public string BinNumber { get; set; } = string.Empty;
    public int Quantity { get; set; }
    public string Status { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
}

/// <summary>
/// 扫码记录
/// </summary>
public class ScanRecord
{
    public DateTime Timestamp { get; set; }
    public string Barcode { get; set; } = string.Empty;
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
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

#endregion
