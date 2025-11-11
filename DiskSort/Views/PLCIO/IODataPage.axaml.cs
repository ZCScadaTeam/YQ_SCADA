using Avalonia;
using Avalonia.Controls;

namespace DiskSortMachine.APP.Views;

public partial class IODataPage : UserControl
{
    public IODataPage()
    {
        InitializeComponent();
        this.AttachedToVisualTree += (_, _) =>
        {
            if (DataContext is PLCIO.PlcSignalViewModel vm)
            {
                this.GetObservable(IsVisibleProperty).Subscribe(visible =>
                {
                    vm.MarkViewReady(visible);
                });
            }
        };
        this.DetachedFromVisualTree += (_, _) =>
        {
            if (DataContext is PLCIO.PlcSignalViewModel vm)
            {
                vm.MarkViewReady(false);
            }
        };
    }
}