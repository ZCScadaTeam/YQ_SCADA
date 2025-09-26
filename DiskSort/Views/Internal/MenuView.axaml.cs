using Avalonia.Controls;
using Avalonia.Markup.Xaml;

// ReSharper disable once CheckNamespace
namespace DiskSortMachine.APP.Views;

public partial class MenuView : UserControl
{
    public MenuView()
    {
        InitializeComponent();
    }

    private void InitializeComponent()
    {
        AvaloniaXamlLoader.Load(this);
    }
}
