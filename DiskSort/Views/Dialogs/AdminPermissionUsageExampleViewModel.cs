using System.Threading.Tasks;
using Avalonia.Controls;
using CommunityToolkit.Mvvm.Input;
using DiskSortMachine.APP.Views.Dialogs;

namespace DiskSortMachine.APP.Views.Dialogs;

/// <summary>
/// 管理员权限功能使用示例 ViewModel
/// 这个文件仅作为示例参考，展示如何在 ViewModel 中使用管理员权限功能
/// </summary>
public partial class AdminPermissionUsageExampleViewModel : ViewModelBase
{
    // 示例1：在按钮点击命令中验证权限
    [RelayCommand]
    private async Task OnDeleteButtonClick()
    {
        // 请求管理员权限（使用静态方法，可从ViewModel调用）
        var hasPermission = await AdminPermissionExtensions.RequestAdminPermissionAsync("删除操作需要管理员权限");
        
        if (!hasPermission)
        {
            await MessageDialogExtensions.ShowWarningAsync("权限验证失败，删除操作已取消");
            return;
        }
        
        // 执行删除操作
        // DeleteSomething();
        await MessageDialogExtensions.ShowSuccessAsync("删除成功");
    }

    // 示例2：控制编辑权限
    private bool _canEdit = false;
    public bool CanEdit
    {
        get => _canEdit;
        set => SetProperty(ref _canEdit, value);
    }

    [RelayCommand]
    private async Task EnableEditMode()
    {
        // 检查是否已通过验证，如果没有则请求验证
        if (!AdminPermissionExtensions.IsAdminAuthenticated())
        {
            var hasPermission = await AdminPermissionExtensions.RequestAdminPermissionAsync("需要管理员权限才能编辑");
            if (!hasPermission)
            {
                return;
            }
        }
        
        CanEdit = true;
    }

    // 示例3：修改密码
    [RelayCommand]
    private async Task ChangeAdminPassword()
    {
        var success = await AdminPermissionExtensions.ShowChangePasswordDialogAsync();
        if (success)
        {
            await MessageDialogExtensions.ShowSuccessAsync("密码修改成功");
        }
    }

    // 示例4：在窗口打开时验证权限
    public static async Task<bool> CheckPermissionBeforeOpenWindow(Window? owner)
    {
        var hasPermission = await owner.RequestAdminPermissionAsync("需要管理员权限才能打开此窗口");
        if (!hasPermission)
        {
            await MessageDialogExtensions.ShowWarningAsync("权限验证失败，无法打开窗口");
        }
        return hasPermission;
    }
}

