using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.VisualTree;

namespace CurveCollect.APP.Views.Config;

public partial class AdminPasswordDialog : UserControl
{
    public AdminPasswordDialog()
    {
        InitializeComponent();
    }

    private void OnConfirmClick(object? sender, RoutedEventArgs e)
    {
        var passwordBox = this.FindControl<TextBox>("PasswordBox");
        if (passwordBox != null)
        {
            var window = (Window?)this.FindAncestorOfType<Window>();
            if (window != null)
            {
                window.Close(passwordBox.Text);
            }
        }
    }

    private void OnCancelClick(object? sender, RoutedEventArgs e)
    {
        var window = (Window?)this.FindAncestorOfType<Window>();
        if (window != null)
        {
            window.Close(null);
        }
    }
}
