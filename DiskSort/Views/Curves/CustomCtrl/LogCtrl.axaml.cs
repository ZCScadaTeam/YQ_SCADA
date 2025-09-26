using Avalonia.Controls;
using Avalonia.Threading;

namespace DiskSortMachine.APP.Views.Curves.CustomCtrl;

public partial class LogCtrl : UserControl
{
    public LogCtrl()
    {
        InitializeComponent();
        
        this.AttachedToVisualTree += (_, _) =>
        {
            if (DataContext is LogViewModel vm)
            {
                vm.NewLogAdd += () =>
                {
                    Dispatcher.UIThread.Post(() =>
                    {
                        LogScrollViewer?.ScrollToEnd();
                    });
                };
            }
        };
    }
}