using Avalonia.Controls;
using DiskSortMachine.APP.Views.Dialogs;

namespace DiskSortMachine.APP.Views.Dialogs;

/// <summary>
/// 管理员权限功能窗口使用示例
/// 这个文件仅作为示例参考，展示如何在 Window 中使用管理员权限功能
/// </summary>
public partial class AdminPermissionWindowExample : Window
{
    public AdminPermissionWindowExample()
    {
        InitializeComponent();
        
        // 在窗口打开时验证权限
        this.Opened += async (s, e) =>
        {
            var hasPermission = await this.RequestAdminPermissionAsync("需要管理员权限才能打开此窗口");
            if (!hasPermission)
            {
                this.Close();
            }
        };
    }
}

