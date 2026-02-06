using Avalonia;
using Avalonia.Controls;
using Avalonia.Markup.Xaml;

namespace DiskSortMachine.APP.Views.Dialogs;

public partial class LanguageSelectionDialog : Window
{
    public LanguageSelectionDialog()
    {
        InitializeComponent();
#if DEBUG
        this.AttachDevTools();
#endif
    }

    private void InitializeComponent()
    {
        AvaloniaXamlLoader.Load(this);
    }
}
