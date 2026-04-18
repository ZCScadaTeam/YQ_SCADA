using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.VisualTree;

namespace CurveCollect.APP.Views.Config;

public partial class RenameFormulaDialog : UserControl
{
    public RenameFormulaDialog()
    {
        InitializeComponent();
    }

    private void CancelButton_Click(object? sender, RoutedEventArgs e)
    {
        if (DataContext is RenameFormulaDialogViewModel vm)
        {
            vm.IsOK = false;
        }
        
        // 关闭对话框
        CloseDialog();
    }

    private void OKButton_Click(object? sender, RoutedEventArgs e)
    {
        if (DataContext is RenameFormulaDialogViewModel vm)
        {
            vm.Validate();
            if (vm.IsOK)
            {
                // 验证通过，关闭对话框
                CloseDialog();
            }
            // 验证失败，保持对话框打开，显示错误信息
        }
    }

    /// <summary>
    /// 关闭对话框
    /// </summary>
    private void CloseDialog()
    {
        // 获取父窗口并关闭
        var window = this.FindAncestorOfType<Window>();
        if (window != null)
        {
            window.Close();
        }
    }
}
