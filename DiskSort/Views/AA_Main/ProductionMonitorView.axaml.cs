using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml;

namespace DiskSortMachine.APP.Views.AA_Main;

public partial class ProductionMonitorView : UserControl
{
    private DataGrid? _summaryGrid;

    public ProductionMonitorView()
    {
        InitializeComponent();
        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
        _summaryGrid = this.FindControl<DataGrid>("SummaryGrid");
        this.DataContextChanged += (_, _) => RebuildSummaryColumns();
        AppGlobal.ScrewCountConfigApplied += OnScrewCountConfigApplied;
    }

    private void OnScrewCountConfigApplied()
    {
        // 配置保存应用后：重建列
        RebuildSummaryColumns();
    }

    private void RebuildSummaryColumns()
    {
        if (_summaryGrid is null)
        {
            return;
        }

        if (DataContext is not ProductionMonitorViewModel vm)
        {
            return;
        }

        var sd = vm.GetCurrentScrewDataConfig();
        var op1Left = Clamp(sd.Op10LeftScrewCount);
        var op1Right = Clamp(sd.Op10RightScrewCount);
        var op2 = Clamp(sd.Op20ScrewCount);

        _summaryGrid.Columns.Clear();

        _summaryGrid.Columns.Add(new DataGridTextColumn { Header = "完成时间", Binding = new Binding(nameof(AssemblySummaryRowVm.CompletedAtLocal)), Width = new DataGridLength(140) });
        _summaryGrid.Columns.Add(new DataGridTextColumn { Header = "料号", Binding = new Binding(nameof(AssemblySummaryRowVm.PartNumber)), Width = new DataGridLength(100) });
        _summaryGrid.Columns.Add(new DataGridTextColumn { Header = "外观码", Binding = new Binding(nameof(AssemblySummaryRowVm.AppearanceBarcode)), Width = new DataGridLength(160) });

        AddScrewColumns("OP1L", "工位1左", op1Left);
        AddScrewColumns("OP1R", "工位1右", op1Right);
        AddScrewColumns("OP2", "工位2", op2);

        _summaryGrid.Columns.Add(new DataGridTextColumn { Header = "初拉力", Binding = new Binding(nameof(AssemblySummaryRowVm.Op3InitialPull)), Width = new DataGridLength(90) });
        _summaryGrid.Columns.Add(new DataGridTextColumn { Header = "末拉力", Binding = new Binding(nameof(AssemblySummaryRowVm.Op3FinalPull)), Width = new DataGridLength(90) });
        _summaryGrid.Columns.Add(new DataGridTextColumn { Header = "总成码", Binding = new Binding(nameof(AssemblySummaryRowVm.AssemblyBarcode)), Width = new DataGridLength(160) });
    }

    private void AddScrewColumns(string prefix, string stationName, int count)
    {
        if (_summaryGrid is null)
        {
            return;
        }

        for (var i = 1; i <= count; i++)
        {
            var tKey = $"{prefix}{i}_T";
            var aKey = $"{prefix}{i}_A";
            _summaryGrid.Columns.Add(new DataGridTextColumn
            {
                Header = $"{stationName}-{i}扭矩",
                Binding = new Binding($"Fields[{tKey}]"),
                Width = new DataGridLength(140),
            });
            _summaryGrid.Columns.Add(new DataGridTextColumn
            {
                Header = $"{stationName}-{i}角度",
                Binding = new Binding($"Fields[{aKey}]"),
                Width = new DataGridLength(140),
            });
        }
    }

    private static int Clamp(int v) => Math.Clamp(v, 1, 50);

    private void InitializeComponent()
    {
        AvaloniaXamlLoader.Load(this);
    }
    private void OnLoaded(object? sender, RoutedEventArgs e)
    {
        if (DataContext is ProductionMonitorViewModel vm)
        {
            vm.OnViewAttached();
        }
    }

    private void OnUnloaded(object? sender, RoutedEventArgs e)
    {
        if (DataContext is ProductionMonitorViewModel vm)
        {
            vm.OnViewDetached();
        }
    }
}
