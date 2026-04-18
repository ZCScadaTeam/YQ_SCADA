using System.Collections.ObjectModel;
using Avalonia.Media;
using Avalonia.Threading;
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
    private const int ScrewRecipeMin = 1;
    private const int ScrewRecipeMax = 50;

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

    /// <summary>工位1左：表格行数 / 配方颗数（与配置 ScrewData.Op10LeftScrewCount 同步）</summary>
    [ObservableProperty] private int _op10LeftRecipe;

    /// <summary>工位1右</summary>
    [ObservableProperty] private int _op10RightRecipe;

    /// <summary>工位2：表格行数 / 配方颗数</summary>
    [ObservableProperty] private int _op20Recipe;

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

        Op10LeftRecipe = ClampRecipe(appConfig.ScrewData.Op10LeftScrewCount);
        Op10RightRecipe = ClampRecipe(appConfig.ScrewData.Op10RightScrewCount);
        Op20Recipe = ClampRecipe(appConfig.ScrewData.Op20ScrewCount);
        Op30AutoPrintAfterComplete = appConfig.ScrewData.Op30AutoPrintAfterComplete;
        _printService.SetModelSelector(modelSelector);

        _liveTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(300) };
        _liveTimer.Tick += (_, _) => RefreshLiveFromCoordinator();
    }

    partial void OnOp30AutoPrintAfterCompleteChanged(bool value)
    {
        _appConfig.ScrewData.Op30AutoPrintAfterComplete = value;
    }

    /// <summary>DataGrid 可视高度（随配方行数变化）</summary>
    public double Op1LeftGridHeight => CalcDataGridHeight(Op10LeftRecipe);

    public double Op1RightGridHeight => CalcDataGridHeight(Op10RightRecipe);

    public double Op2GridHeight => CalcDataGridHeight(Op20Recipe);

    private static double CalcDataGridHeight(int rowCount) =>
        Math.Max(100, Math.Min(560, 40 + ClampRecipe(rowCount) * 30));

    partial void OnOp10LeftRecipeChanged(int value)
    {
        _appConfig.ScrewData.Op10LeftScrewCount = ClampRecipe(value);
        NotifyGridHeights();
        RefreshLiveFromCoordinator();
    }

    partial void OnOp10RightRecipeChanged(int value)
    {
        _appConfig.ScrewData.Op10RightScrewCount = ClampRecipe(value);
        NotifyGridHeights();
        RefreshLiveFromCoordinator();
    }

    partial void OnOp20RecipeChanged(int value)
    {
        _appConfig.ScrewData.Op20ScrewCount = ClampRecipe(value);
        NotifyGridHeights();
        RefreshLiveFromCoordinator();
    }

    private void NotifyGridHeights()
    {
        OnPropertyChanged(nameof(Op1LeftGridHeight));
        OnPropertyChanged(nameof(Op1RightGridHeight));
        OnPropertyChanged(nameof(Op2GridHeight));
    }

    public void OnViewAttached()
    {
        _coordinator.SummaryNeedsRefresh += OnSummaryNeedsRefresh;
        _liveTimer.Start();
        _ = LoadSummaryAsync();
    }

    public void OnViewDetached()
    {
        _coordinator.SummaryNeedsRefresh -= OnSummaryNeedsRefresh;
        _liveTimer.Stop();
    }

    private void OnSummaryNeedsRefresh()
    {
        Dispatcher.UIThread.Post(() => _ = LoadSummaryAsync());
    }

    [RelayCommand]
    private void SaveScrewRecipe()
    {
        var sd = _appConfig.ScrewData;
        var path = AppGlobal.AutoPackageConfigJsonPath;
        if (string.IsNullOrWhiteSpace(path))
        {
            _logger.Warn("[配方] 未设置 AutoPackageConfigJsonPath，无法写入配置文件");
            return;
        }

        try
        {
            ConfigLoader.SaveToFile(_appConfig, path);
            _logger.Info(
                $"[配方] 已写入配置文件: 工位1左={sd.Op10LeftScrewCount}, 右={sd.Op10RightScrewCount}, 工位2={sd.Op20ScrewCount}, 工位3完成自动打印={sd.Op30AutoPrintAfterComplete} → {path}");
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "[配方] 保存配置文件失败");
        }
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

    private static int ClampRecipe(int v) => Math.Clamp(v, ScrewRecipeMin, ScrewRecipeMax);

    private void RefreshLiveFromCoordinator()
    {
        try
        {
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
            foreach (var r in list)
            {
                SummaryRows.Add(AssemblySummaryRowVm.FromRecord(r));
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
    public string Op3PullSummary { get; init; } = "";

    public static AssemblySummaryRowVm FromRecord(ProductAssemblyRecord r)
    {
        var completed = r.CompletedAtUtc?.ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss") ?? "";
        var pull = r.Op3InitialPull is null && r.Op3FinalPull is null
            ? "—"
            : $"OP3初{(r.Op3InitialPull ?? 0):F3}/末{(r.Op3FinalPull ?? 0):F3}";
        return new AssemblySummaryRowVm
        {
            CompletedAtLocal = completed,
            AssemblyBarcode = r.AssemblyBarcode ?? "",
            AppearanceBarcode = r.AppearanceBarcode ?? "",
            PartNumber = r.PartNumber ?? "",
            Op3PullSummary = pull,
        };
    }
}
