using System.Collections.ObjectModel;
using Avalonia.Media;
using Avalonia.Threading;
using DiskSortMachine.APP.Config;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CurveCollect.APP.Serives;
using CurveCollect.APP.Views.Curves.CustomCtrl;
using DiskSortMachine.APP.Config;
using DiskSortMachine.APP.Models;
using DiskSortMachine.APP.Services.Communication;
using DiskSortMachine.APP.Services.Business.ScrewProcess;
using DiskSortMachine.APP.Views;
using INET.Tools;
using ZC.IOC;

namespace DiskSortMachine.APP.Views.AA_Main;

public partial class ProductionMonitorViewModel : ViewModelBase
{
    private const int SummaryTake = 20;

    private readonly ScrewProcessCoordinator _coordinator;
    private readonly ProductAssemblyRecordService _assemblyDb;
    private readonly AutoPackageAppConfig _appConfig;
    private readonly AppLogger _logger;
    private readonly DispatcherTimer _liveTimer;
    private readonly ModelSelectorViewModel _modelSelector;
    private readonly PrintService _printService;
    private readonly ScrewGunTcpService _screwGunTcpService;

    public ObservableCollection<ScrewRowVm> Op1LeftRows { get; } = new();
    public ObservableCollection<ScrewRowVm> Op1RightRows { get; } = new();
    public ObservableCollection<ScrewRowVm> Op2Rows { get; } = new();
    public ObservableCollection<AssemblySummaryRowVm> SummaryRows { get; } = new();

    [ObservableProperty] private string _op3InitialPullDisplay = "—";
    [ObservableProperty] private string _op3FinalPullDisplay = "—";
    [ObservableProperty] private string _assemblyBarcodeDisplay = "—";

    [ObservableProperty] private string _op1BarcodeStatusText = "条码 —";
    [ObservableProperty] private IBrush _op1BarcodeStatusBrush = Brushes.Gray;

    [ObservableProperty] private string _op2BarcodeStatusText = "条码 —";
    [ObservableProperty] private IBrush _op2BarcodeStatusBrush = Brushes.Gray;

    [ObservableProperty] private string _op3BarcodeStatusText = "条码 —";
    [ObservableProperty] private IBrush _op3BarcodeStatusBrush = Brushes.Gray;

    [ObservableProperty] private string _op10LeftGunConnText = "工位1左枪：未连接";
    [ObservableProperty] private IBrush _op10LeftGunConnBrush = Brushes.Red;
    [ObservableProperty] private string _op10RightGunConnText = "工位1右枪：未连接";
    [ObservableProperty] private IBrush _op10RightGunConnBrush = Brushes.Red;
    [ObservableProperty] private string _op20GunConnText = "工位2枪：未连接";
    [ObservableProperty] private IBrush _op20GunConnBrush = Brushes.Red;

    /// <summary>工位3 流程完成后是否自动打印（ScrewData.Op30AutoPrintAfterComplete）。</summary>
    [ObservableProperty] private bool _op30AutoPrintAfterComplete;

    /// <summary>工位3 上方：型号（配方）切换，与全局 Formula / 打印配方一致。</summary>
    public ModelSelectorViewModel ModelSelector => _modelSelector;

    public ProductionMonitorViewModel(
        ScrewProcessCoordinator coordinator,
        ProductAssemblyRecordService assemblyDb,
        AutoPackageAppConfig appConfig,
        ModelSelectorViewModel modelSelector,
        PrintService printService,
        ScrewGunTcpService screwGunTcpService,
        [Inject(Name = nameof(ProductionMonitorViewModel))] AppLogger logger)
        : base()
    {
        _coordinator = coordinator;
        _assemblyDb = assemblyDb;
        _appConfig = appConfig;
        _modelSelector = modelSelector;
        _printService = printService;
        _screwGunTcpService = screwGunTcpService;
        _logger = logger;
        Op30AutoPrintAfterComplete = appConfig.ScrewData.Op30AutoPrintAfterComplete;
        _printService.SetModelSelector(modelSelector);

        _liveTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(300) };
        _liveTimer.Tick += (_, _) => RefreshLiveFromCoordinator();
    }

    public ScrewDataConfig GetCurrentScrewDataConfig() => _appConfig.ScrewData;

    partial void OnOp30AutoPrintAfterCompleteChanged(bool value)
    {
        _appConfig.ScrewData.Op30AutoPrintAfterComplete = value;
    }

    /// <summary>DataGrid 可视高度（随配置颗数变化）</summary>
    public double Op1LeftGridHeight => CalcDataGridHeight(_appConfig.ScrewData.Op10LeftScrewCount);

    public double Op1RightGridHeight => CalcDataGridHeight(_appConfig.ScrewData.Op10RightScrewCount);

    public double Op2GridHeight => CalcDataGridHeight(_appConfig.ScrewData.Op20ScrewCount);

    // Avalonia DataGrid 的实际布局会包含：表头、网格线、边框等像素，按“估算高度”容易裁掉最后一行。
    // 这里固定用与 XAML 一致的 RowHeight/HeaderHeight，并额外给一点 buffer，确保最后一行无需滚动即可完整显示。
    private const double GridRowHeight = 30;
    private const double GridHeaderHeight = 34;
    private const double GridExtraBuffer = 12;

    private static double CalcDataGridHeight(int rowCount)
    {
        var n = ClampRecipe(rowCount);
        var h = GridHeaderHeight + n * GridRowHeight + GridExtraBuffer;
        return Math.Max(110, Math.Min(720, h));
    }

    private int _lastOp10LeftCount = -1;
    private int _lastOp10RightCount = -1;
    private int _lastOp20Count = -1;

    private void NotifyGridHeightsIfNeeded()
    {
        var sd = _appConfig.ScrewData;
        if (sd.Op10LeftScrewCount != _lastOp10LeftCount)
        {
            _lastOp10LeftCount = sd.Op10LeftScrewCount;
            OnPropertyChanged(nameof(Op1LeftGridHeight));
        }
        if (sd.Op10RightScrewCount != _lastOp10RightCount)
        {
            _lastOp10RightCount = sd.Op10RightScrewCount;
            OnPropertyChanged(nameof(Op1RightGridHeight));
        }
        if (sd.Op20ScrewCount != _lastOp20Count)
        {
            _lastOp20Count = sd.Op20ScrewCount;
            OnPropertyChanged(nameof(Op2GridHeight));
        }
    }

    public void OnViewAttached()
    {
        _coordinator.SummaryNeedsRefresh += OnSummaryNeedsRefresh;
        AppGlobal.ScrewCountConfigApplied += OnScrewCountConfigApplied;
        _liveTimer.Start();
        _ = LoadSummaryAsync();
    }

    public void OnViewDetached()
    {
        _coordinator.SummaryNeedsRefresh -= OnSummaryNeedsRefresh;
        AppGlobal.ScrewCountConfigApplied -= OnScrewCountConfigApplied;
        _liveTimer.Stop();
    }

    private void OnScrewCountConfigApplied()
    {
        Dispatcher.UIThread.Post(() =>
        {
            NotifyGridHeightsIfNeeded();
            _ = LoadSummaryAsync();
        });
    }

    private void OnSummaryNeedsRefresh()
    {
        Dispatcher.UIThread.Post(() => _ = LoadSummaryAsync());
    }

    [RelayCommand]
    private void ManualPrintLabel()
    {
        _printService.SetModelSelector(_modelSelector);
        try
        {
            _logger.Info("[打印] 手动触发 PrintService.Print()");
            if (!_printService.Print())
            {
                _logger.Warn("[打印] 手动打印返回 false，请检查当前型号与打印机");
            }
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "[打印] 手动打印异常");
        }
    }

    private static int ClampRecipe(int v) => Math.Clamp(v, 1, 50);

    private void RefreshLiveFromCoordinator()
    {
        try
        {
            NotifyGridHeightsIfNeeded();
            var s = _coordinator.GetSnapshot();
            Op3InitialPullDisplay = FormatPull(s.Op3InitialPull);
            Op3FinalPullDisplay = FormatPull(s.Op3FinalPull);
            AssemblyBarcodeDisplay = string.IsNullOrEmpty(s.AssemblyBarcode) ? "—" : s.AssemblyBarcode;
            ApplyBarcodeStatus(s.Op1LastBarcodeOk, s.Op1LastBarcodeText, out var t1, out var b1);
            Op1BarcodeStatusText = t1;
            Op1BarcodeStatusBrush = b1;
            ApplyBarcodeStatus(s.Op2LastBarcodeOk, s.Op2LastBarcodeText, out var t2, out var b2);
            Op2BarcodeStatusText = t2;
            Op2BarcodeStatusBrush = b2;
            ApplyBarcodeStatus(s.Op3LastBarcodeOk, s.Op3LastBarcodeText, out var t3, out var b3);
            Op3BarcodeStatusText = t3;
            Op3BarcodeStatusBrush = b3;

            RefreshScrewGunConnectionPanel();
            ReplaceRows(Op1LeftRows, s.Op1Left);
            ReplaceRows(Op1RightRows, s.Op1Right);
            ReplaceRows(Op2Rows, s.Op2);
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "刷新生产监控界面失败");
        }
    }

    private void RefreshScrewGunConnectionPanel()
    {
        var snap = _screwGunTcpService.GetSnapshot();
        Op10LeftGunConnText = $"工位1左枪：{(snap.Op10LeftConnected ? "已连接" : "未连接")}";
        Op10LeftGunConnBrush = snap.Op10LeftConnected ? Brushes.ForestGreen : Brushes.Red;
        Op10RightGunConnText = $"工位1右枪：{(snap.Op10RightConnected ? "已连接" : "未连接")}";
        Op10RightGunConnBrush = snap.Op10RightConnected ? Brushes.ForestGreen : Brushes.Red;
        Op20GunConnText = $"工位2枪：{(snap.Op20Connected ? "已连接" : "未连接")}";
        Op20GunConnBrush = snap.Op20Connected ? Brushes.ForestGreen : Brushes.Red;
    }

    private static void ReplaceRows(ObservableCollection<ScrewRowVm> target, IReadOnlyList<ScrewRowSnapshot> rows)
    {
        if (target.Count == rows.Count)
        {
            var same = true;
            for (var i = 0; i < rows.Count; i++)
            {
                if (target[i].Index != rows[i].Index ||
                    target[i].Torque != rows[i].Torque ||
                    target[i].Angle != rows[i].Angle)
                {
                    same = false;
                    break;
                }
            }

            if (same)
            {
                return;
            }
        }

        target.Clear();
        foreach (var r in rows)
        {
            target.Add(new ScrewRowVm(r.Index, r.Torque, r.Angle));
        }
    }

    private static string FormatPull(float? v) =>
        v is null ? "—" : $"{v.Value:F3}";

    private static void ApplyBarcodeStatus(bool? ok, string barcodeText, out string text, out IBrush brush)
    {
        switch (ok)
        {
            case true:
                text = string.IsNullOrWhiteSpace(barcodeText) ? "条码 OK" : barcodeText;
                brush = new SolidColorBrush(0xFF2E7D32);
                break;
            case false:
                text = "条码 NG";
                brush = new SolidColorBrush(0xFFC62828);
                break;
            default:
                text = "条码 —";
                brush = new SolidColorBrush(0xFF9E9E9E);
                break;
        }
    }

    private async Task LoadSummaryAsync()
    {
        try
        {
            var list = await _assemblyDb.QueryLatestCompletedAsync(SummaryTake).ConfigureAwait(true);
            SummaryRows.Clear();
            var sd = _appConfig.ScrewData;
            foreach (var r in list)
            {
                SummaryRows.Add(AssemblySummaryRowVm.FromRecord(r, sd.Op10LeftScrewCount, sd.Op10RightScrewCount, sd.Op20ScrewCount));
            }
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "加载总成汇总失败");
        }
    }
}

public sealed class ScrewRowVm
{
    public ScrewRowVm(int index, string torque, string angle)
    {
        Index = index;
        Torque = torque;
        Angle = angle;
    }

    public int Index { get; }
    public string Torque { get; }
    public string Angle { get; }
}

public sealed class AssemblySummaryRowVm
{
    public string CompletedAtLocal { get; init; } = "";
    public string AssemblyBarcode { get; init; } = "";
    public string AppearanceBarcode { get; init; } = "";
    public string PartNumber { get; init; } = "";
    public string Op3InitialPull { get; init; } = "";
    public string Op3FinalPull { get; init; } = "";

    public Dictionary<string, string> Fields { get; init; } = new();

    public static AssemblySummaryRowVm FromRecord(ProductAssemblyRecord r, int op1LeftCount, int op1RightCount, int op2Count)
    {
        var completed = r.CompletedAtUtc?.ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss") ?? "";
        var p1 = r.Op3InitialPull is null ? "0.000" : $"{r.Op3InitialPull.Value:F3}";
        var p2 = r.Op3FinalPull is null ? "0.000" : $"{r.Op3FinalPull.Value:F3}";
        var fields = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        FillScrewFields(fields, "OP1L", op1LeftCount, r.Op1LeftScrewsJson);
        FillScrewFields(fields, "OP1R", op1RightCount, r.Op1RightScrewsJson);
        FillScrewFields(fields, "OP2", op2Count, r.Op2ScrewsJson);
        return new AssemblySummaryRowVm
        {
            CompletedAtLocal = completed,
            AssemblyBarcode = r.AssemblyBarcode ?? "",
            AppearanceBarcode = r.AppearanceBarcode ?? "",
            PartNumber = r.PartNumber ?? "",
            Op3InitialPull = p1,
            Op3FinalPull = p2,
            Fields = fields,
        };
    }

    private static void FillScrewFields(Dictionary<string, string> dest, string prefix, int count, string? json)
    {
        count = Math.Clamp(count, 1, 50);
        var list = DeserializeShots(json);

        for (var i = 1; i <= count; i++)
        {
            var shot = list.FirstOrDefault(x => x.Index == i) ?? (i <= list.Count ? list[i - 1] : null);
            dest[$"{prefix}{i}_T"] = shot?.Torque ?? "0";
            dest[$"{prefix}{i}_A"] = shot?.Angle ?? "0";
        }
    }

    private static List<ScrewShotData> DeserializeShots(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return [];
        }

        try
        {
            return System.Text.Json.JsonSerializer.Deserialize<List<ScrewShotData>>(json) ?? [];
        }
        catch
        {
            return [];
        }
    }
}
