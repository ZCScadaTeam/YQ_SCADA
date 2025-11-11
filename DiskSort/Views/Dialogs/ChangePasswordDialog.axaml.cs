using Avalonia.Controls;

namespace DiskSortMachine.APP.Views.Dialogs;

public partial class ChangePasswordDialog : Window
{
    public ChangePasswordDialog()
    {
        InitializeComponent();
        // 窗口加载后聚焦到当前密码输入框
        this.Opened += (s, e) => CurrentPasswordTextBox.Focus();
    }
}

