using Avalonia.Controls;
using ZC.IOC;

// ReSharper disable CheckNamespace
namespace DiskSortMachine.APP.Views;

public partial class SplashWindow : Ursa.Controls.SplashWindow
{
    public SplashWindow()
    {
        InitializeComponent();
    }

    protected override async Task<Window?> CreateNextWindow()
    {
        if (DialogResult is true)
        {
            var mainWindow = App.Core.IOC.Get<MainWindow>();
            mainWindow.DataContext = App.Core.IOC.Get<MainWindowViewModel>();
            return mainWindow;
        }

        return null;
    }
}