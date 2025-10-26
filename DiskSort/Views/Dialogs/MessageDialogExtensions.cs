using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Threading;

namespace DiskSortMachine.APP.Views.Dialogs;

/// <summary>
/// 消息对话框扩展类
/// </summary>
public static class MessageDialogExtensions
{
    /// <summary>
    /// 显示信息提示对话框（蓝色）
    /// </summary>
    /// <param name="message">消息内容</param>
    /// <param name="title">对话框标题</param>
    public static Task ShowInfoAsync(string message, string title = "信息")
    {
        return ShowMessageAsync(message, title, MessageType.Info);
    }

    /// <summary>
    /// 显示成功提示对话框（绿色）
    /// </summary>
    /// <param name="message">消息内容</param>
    /// <param name="title">对话框标题</param>
    public static Task ShowSuccessAsync(string message, string title = "成功")
    {
        return ShowMessageAsync(message, title, MessageType.Success);
    }

    /// <summary>
    /// 显示警告提示对话框（橙色）
    /// </summary>
    /// <param name="message">消息内容</param>
    /// <param name="title">对话框标题</param>
    public static Task ShowWarningAsync(string message, string title = "警告")
    {
        return ShowMessageAsync(message, title, MessageType.Warning);
    }

    /// <summary>
    /// 显示错误提示对话框（红色）
    /// </summary>
    /// <param name="message">消息内容</param>
    /// <param name="title">对话框标题</param>
    public static Task ShowErrorAsync(string message, string title = "错误")
    {
        return ShowMessageAsync(message, title, MessageType.Error);
    }

    /// <summary>
    /// 显示自定义消息对话框
    /// </summary>
    /// <param name="message">消息内容</param>
    /// <param name="title">对话框标题</param>
    /// <param name="messageType">消息类型</param>
    public static Task ShowMessageAsync(string message, string title = "提示", MessageType messageType = MessageType.Info)
    {
        return Dispatcher.UIThread.InvokeAsync(async () =>
        {
            try
            {
                var vm = new MessageDialogViewModel(message, title, messageType);
                var dialog = new MessageDialog
                {
                    DataContext = vm
                };

                // 设置关闭动作
                vm.CloseAction = () => dialog.Close();

                // 获取主窗口
                var mainWindow = Application.Current?.ApplicationLifetime is 
                    IClassicDesktopStyleApplicationLifetime desktop
                    ? desktop.MainWindow
                    : null;

                if (mainWindow != null)
                {
                    await dialog.ShowDialog(mainWindow);
                }
                else
                {
                    // 如果无法获取主窗口，直接显示窗口
                    dialog.Show();
                }
            }
            catch (Exception ex)
            {
                // 如果对话框显示失败，输出到控制台
                Console.WriteLine($"显示消息对话框失败: {ex.Message}");
            }
        });
    }

    /// <summary>
    /// 在指定窗口上显示消息对话框
    /// </summary>
    /// <param name="owner">父窗口</param>
    /// <param name="message">消息内容</param>
    /// <param name="title">对话框标题</param>
    /// <param name="messageType">消息类型</param>
    public static Task ShowMessageAsync(this Window owner, string message, string title = "提示", MessageType messageType = MessageType.Info)
    {
        return Dispatcher.UIThread.InvokeAsync(async () =>
        {
            var vm = new MessageDialogViewModel(message, title, messageType);
            var dialog = new MessageDialog
            {
                DataContext = vm
            };

            // 设置关闭动作
            vm.CloseAction = () => dialog.Close();

            await dialog.ShowDialog(owner);
        });
    }
}

