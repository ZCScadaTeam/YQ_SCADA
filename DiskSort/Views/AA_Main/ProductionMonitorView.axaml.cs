using Avalonia.Controls;
using Avalonia.Interactivity;

namespace DiskSortMachine.APP.Views.AA_Main;

public partial class ProductionMonitorView : UserControl
{
    public ProductionMonitorView()
    {
        InitializeComponent();
        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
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
