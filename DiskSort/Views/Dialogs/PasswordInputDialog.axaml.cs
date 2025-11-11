using Avalonia.Controls;
using Avalonia.Input;

namespace DiskSortMachine.APP.Views.Dialogs;

public partial class PasswordInputDialog : Window
{
    public PasswordInputDialog()
    {
        InitializeComponent();
        // 窗口加载后聚焦到密码输入框
        this.Opened += (s, e) => PasswordTextBox.Focus();
    }

    private void PasswordTextBox_OnKeyDown(object? sender, KeyEventArgs e)
    {
        // 按Enter键确认
        if (e.Key == Key.Enter)
        {
            if (DataContext is PasswordInputDialogViewModel vm)
            {
                vm.Confirm();
            }
        }
    }
}

