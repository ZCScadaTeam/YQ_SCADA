using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Threading;
using DiskSortMachine.APP.Services;
using DiskSortMachine.APP.Views.Dialogs;
using ZC.IOC;

namespace DiskSortMachine.APP.Views.Dialogs;

/// <summary>
/// 管理员权限扩展方法
/// </summary>
public static class AdminPermissionExtensions
{
    /// <summary>
    /// 显示密码输入对话框并验证权限（静态方法，可从任何地方调用，如ViewModel）
    /// </summary>
    /// <param name="title">对话框标题</param>
    /// <param name="owner">父窗口，如果为null则自动查找主窗口</param>
    /// <returns>如果验证成功返回true，否则返回false</returns>
    public static async Task<bool> RequestAdminPermissionAsync(string title = "管理员权限验证", Window? owner = null)
    {
        return await RequestAdminPermissionAsyncInternal(owner, title);
    }

    /// <summary>
    /// 显示密码输入对话框并验证权限（扩展方法，用于Window，owner为null时自动查找主窗口）
    /// </summary>
    /// <param name="owner">父窗口</param>
    /// <param name="title">对话框标题</param>
    /// <returns>如果验证成功返回true，否则返回false</returns>
    public static async Task<bool> RequestAdminPermissionAsync(this Window? owner, string title = "管理员权限验证")
    {
        return await RequestAdminPermissionAsyncInternal(owner, title);
    }

    /// <summary>
    /// 显示密码输入对话框并验证权限（内部实现方法）
    /// </summary>
    private static async Task<bool> RequestAdminPermissionAsyncInternal(Window? owner, string title)
    {
        var adminService = App.Core.IOC.Get<AdminPermissionService>();
        
        /*
        // 如果已经通过验证，直接返回true
        if (adminService.IsAuthenticated)
        {
            return true;
        }
        */

        return await Dispatcher.UIThread.InvokeAsync(async () =>
        {
            try
            {
                var vm = new PasswordInputDialogViewModel(title);
                var dialog = new PasswordInputDialog
                {
                    DataContext = vm
                };
                ////dialog.Height = 300;
                string? password = null;
                vm.CloseAction = (pwd) =>
                {
                    password = pwd;
                    dialog.Close();
                };

                // 获取主窗口
                var mainWindow = owner ?? (Application.Current?.ApplicationLifetime is
                    IClassicDesktopStyleApplicationLifetime desktop
                    ? desktop.MainWindow
                    : null);

                if (mainWindow != null)
                {
                    await dialog.ShowDialog(mainWindow);
                }
                else
                {
                    dialog.Show();
                    // 等待窗口关闭
                    await Task.Run(() =>
                    {
                        while (dialog.IsVisible)
                        {
                            Task.Delay(100).Wait();
                        }
                    });
                }

                if (string.IsNullOrEmpty(password))
                {
                    return false;
                }

                return adminService.Authenticate(password);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"显示密码对话框失败: {ex.Message}");
                return false;
            }
        });
    }

    /// <summary>
    /// 显示修改密码对话框（扩展方法，用于Window，owner为null时自动查找主窗口）
    /// </summary>
    /// <param name="owner">父窗口，如果为null则自动查找主窗口</param>
    /// <returns>如果修改成功返回true，否则返回false</returns>
    public static async Task<bool> ShowChangePasswordDialogAsync(this Window? owner)
    {
        return await ShowChangePasswordDialogAsyncInternal(owner);
    }

    /// <summary>
    /// 显示修改密码对话框（静态方法，可从任何地方调用，如ViewModel，自动查找主窗口）
    /// </summary>
    /// <returns>如果修改成功返回true，否则返回false</returns>
    public static async Task<bool> ShowChangePasswordDialogAsync()
    {
        return await ShowChangePasswordDialogAsyncInternal(null);
    }

    /// <summary>
    /// 显示修改密码对话框（内部实现方法）
    /// </summary>
    private static async Task<bool> ShowChangePasswordDialogAsyncInternal(Window? owner)
    {
        return await Dispatcher.UIThread.InvokeAsync(async () =>
        {
            try
            {
                var vm = new ChangePasswordDialogViewModel();
                var dialog = new ChangePasswordDialog
                {
                    DataContext = vm
                };

                bool? result = null;
                vm.CloseAction = (success) =>
                {
                    result = success;
                    dialog.Close();
                };

                // 获取主窗口
                var mainWindow = owner ?? (Application.Current?.ApplicationLifetime is
                    IClassicDesktopStyleApplicationLifetime desktop
                    ? desktop.MainWindow
                    : null);

                if (mainWindow != null)
                {
                    await dialog.ShowDialog(mainWindow);
                }
                else
                {
                    dialog.Show();
                    // 等待窗口关闭
                    await Task.Run(() =>
                    {
                        while (dialog.IsVisible)
                        {
                            Task.Delay(100).Wait();
                        }
                    });
                }

                return result ?? false;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"显示修改密码对话框失败: {ex.Message}");
                return false;
            }
        });
    }

    /// <summary>
    /// 检查是否已通过管理员权限验证
    /// </summary>
    /// <returns>如果已通过验证返回true，否则返回false</returns>
    public static bool IsAdminAuthenticated()
    {
        var adminService = App.Core.IOC.Get<AdminPermissionService>();
        return adminService.IsAuthenticated;
    }

    /// <summary>
    /// 清除管理员权限验证状态
    /// </summary>
    public static void ClearAdminAuthentication()
    {
        var adminService = App.Core.IOC.Get<AdminPermissionService>();
        adminService.Logout();
    }
}

