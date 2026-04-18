using System.Collections.ObjectModel;
using Avalonia.Media;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using DiskSortMachine.APP.Models;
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
    private readonly AppLogger _logger;
    private readonly DispatcherTimer _liveTimer;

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

    public ProductionMonitorViewModel(
        ScrewProcessCoordinator coordinator,
        ProductAssemblyRecordService assemblyDb,
        [Inject(Name = nameof(ProductionMonitorViewModel))] AppLogger logger)
        : base()
    {
        _coordinator = coordinator;
        _assemblyDb = assemblyDb;
        _logger = logger;

        _liveTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(300) };
        _liveTimer.Tick += (_, _) => RefreshLiveFromCoordinator();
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

    private void RefreshLiveFromCoordinator()
    {
        try
        {
            var s = _coordinator.GetSnapshot();
            Op3InitialPullDisplay = FormatPull(s.Op3InitialPull);
            Op3FinalPullDisplay = FormatPull(s.Op3FinalPull);
            AssemblyBarcodeDisplay = string.IsNullOrEmpty(s.AssemblyBarcode) ? "—" : s.AssemblyBarcode;
            ApplyBarcodeStatus(s.Op1LastBarcodeOk, out var t1, out var b1);
            Op1BarcodeStatusText = t1;
            Op1BarcodeStatusBrush = b1;
            ApplyBarcodeStatus(s.Op2LastBarcodeOk, out var t2, out var b2);
            Op2BarcodeStatusText = t2;
            Op2BarcodeStatusBrush = b2;
            ApplyBarcodeStatus(s.Op3LastBarcodeOk, out var t3, out var b3);
            Op3BarcodeStatusText = t3;
            Op3BarcodeStatusBrush = b3;

            ReplaceRows(Op1LeftRows, s.Op1Left);
            ReplaceRows(Op1RightRows, s.Op1Right);
            ReplaceRows(Op2Rows, s.Op2);
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "刷新生产监控界面失败");
        }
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

    private static void ApplyBarcodeStatus(bool? ok, out string text, out IBrush brush)
    {
        switch (ok)
        {
            case true:
                text = "条码 OK";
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
