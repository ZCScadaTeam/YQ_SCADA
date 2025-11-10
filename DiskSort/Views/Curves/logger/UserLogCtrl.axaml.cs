using Avalonia.Controls;
using Avalonia.Threading;
using DiskSortMachine.APP.Views.Curves.CustomCtrl;

namespace DiskSortMachine.APP.Views.Curves.logger;

public partial class UserLogCtrl : UserControl
{
    public UserLogCtrl()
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