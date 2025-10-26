using System;
using System.Threading.Tasks;

namespace DiskSortMachine.APP.Views.Dialogs;

/// <summary>
/// MessageDialog 使用示例（仅供参考，不参与编译）
/// </summary>
public static class MessageDialogExample
{
    /// <summary>
    /// 示例 1：基本用法 - 四种消息类型
    /// </summary>
    public static async Task Example_BasicUsage()
    {
        // 信息提示（蓝色）
        await MessageDialogExtensions.ShowInfoAsync("系统已准备就绪");
        
        // 成功提示（绿色）
        await MessageDialogExtensions.ShowSuccessAsync("数据保存成功！");
        
        // 警告提示（橙色）
        await MessageDialogExtensions.ShowWarningAsync("磁盘空间不足，请及时清理");
        
        // 错误提示（红色）
        await MessageDialogExtensions.ShowErrorAsync("PLC 连接失败，请检查网络");
    }

    /// <summary>
    /// 示例 2：自定义标题
    /// </summary>
    public static async Task Example_CustomTitle()
    {
        await MessageDialogExtensions.ShowInfoAsync(
            "配置文件已加载完成，共 125 项配置",
            "配置加载"
        );
        
        await MessageDialogExtensions.ShowSuccessAsync(
            "配方已成功导入\n\n导入数量: 50 个\n耗时: 2.3 秒",
            "导入成功"
        );
    }

    /// <summary>
    /// 示例 3：在异常处理中使用
    /// </summary>
    public static async Task Example_ExceptionHandling()
    {
        try
        {
            // 模拟可能出错的操作
            // SaveConfiguration();
            
            await MessageDialogExtensions.ShowSuccessAsync(
                "配置保存成功！",
                "保存操作"
            );
        }
        catch (Exception ex)
        {
            await MessageDialogExtensions.ShowErrorAsync(
                $"保存失败！\n\n错误详情：\n{ex.Message}",
                "保存失败"
            );
        }
    }

    /// <summary>
    /// 示例 4：数据验证提示
    /// </summary>
    public static async Task<bool> Example_Validation(string userName, string password)
    {
        if (string.IsNullOrEmpty(userName))
        {
            await MessageDialogExtensions.ShowWarningAsync(
                "用户名不能为空！\n\n请输入有效的用户名",
                "输入验证"
            );
            return false;
        }
        
        if (string.IsNullOrEmpty(password))
        {
            await MessageDialogExtensions.ShowWarningAsync(
                "密码不能为空！\n\n请输入密码",
                "输入验证"
            );
            return false;
        }
        
        return true;
    }

    /// <summary>
    /// 示例 5：PLC 连接状态提示
    /// </summary>
    public static async Task Example_PlcConnection(bool isConnected, string ip, int port, string? errorMsg = null)
    {
        if (isConnected)
        {
            await MessageDialogExtensions.ShowSuccessAsync(
                $"PLC 连接成功！\n\nIP 地址: {ip}\n端口: {port}\n状态: 已连接",
                "PLC 连接"
            );
        }
        else
        {
            await MessageDialogExtensions.ShowErrorAsync(
                $"PLC 连接失败！\n\nIP 地址: {ip}\n端口: {port}\n\n错误信息:\n{errorMsg ?? "未知错误"}",
                "连接失败"
            );
        }
    }

    /// <summary>
    /// 示例 6：文件操作反馈
    /// </summary>
    public static async Task Example_FileOperations(string filePath, bool success, string? error = null)
    {
        if (success)
        {
            await MessageDialogExtensions.ShowSuccessAsync(
                $"文件导出成功！\n\n保存位置:\n{filePath}\n\n可以在文件管理器中打开查看",
                "导出成功"
            );
        }
        else
        {
            await MessageDialogExtensions.ShowErrorAsync(
                $"文件导出失败！\n\n目标路径:\n{filePath}\n\n错误原因:\n{error ?? "未知错误"}",
                "导出失败"
            );
        }
    }

    /// <summary>
    /// 示例 7：在后台线程中使用（自动切换到 UI 线程）
    /// </summary>
    public static void Example_BackgroundThread()
    {
        Task.Run(async () =>
        {
            // 模拟耗时操作
            await Task.Delay(2000);
            
            // 自动在 UI 线程上显示（无需手动调度）
            await MessageDialogExtensions.ShowInfoAsync(
                "后台任务处理完成！\n\n处理时间: 2.0 秒\n处理数量: 1000 条",
                "任务完成"
            );
        });
    }

    /// <summary>
    /// 示例 8：自定义消息类型
    /// </summary>
    public static async Task Example_CustomMessageType()
    {
        // 使用自定义类型
        await MessageDialogExtensions.ShowMessageAsync(
            message: "这是一个自定义类型的消息",
            title: "自定义对话框",
            messageType: MessageType.Warning
        );
    }

    /// <summary>
    /// 示例 9：长文本显示（自动滚动）
    /// </summary>
    public static async Task Example_LongText()
    {
        var longMessage = @"系统检测到以下问题：

1. 内存使用率过高（85%）
2. CPU 温度偏高（78°C）
3. 磁盘剩余空间不足（15GB）
4. 网络延迟较高（250ms）
5. 部分服务响应缓慢

建议操作：
- 关闭不必要的应用程序
- 检查系统散热
- 清理磁盘空间
- 检查网络连接
- 重启相关服务

详细日志请查看系统日志文件。";

        await MessageDialogExtensions.ShowWarningAsync(
            longMessage,
            "系统健康检查"
        );
    }

    /// <summary>
    /// 示例 10：实际业务场景 - 配方保存
    /// </summary>
    public static async Task<bool> Example_SaveRecipe(string recipeName)
    {
        try
        {
            // 1. 验证配方名称
            if (string.IsNullOrWhiteSpace(recipeName))
            {
                await MessageDialogExtensions.ShowWarningAsync(
                    "配方名称不能为空！\n\n请输入有效的配方名称",
                    "保存配方"
                );
                return false;
            }

            // 2. 检查配方是否已存在
            // if (RecipeExists(recipeName))
            // {
            //     await MessageDialogExtensions.ShowWarningAsync(
            //         $"配方 '{recipeName}' 已存在！\n\n请使用其他名称或删除现有配方",
            //         "配方重复"
            //     );
            //     return false;
            // }

            // 3. 保存配方
            // SaveRecipeToDatabase(recipeName);

            // 4. 显示成功消息
            await MessageDialogExtensions.ShowSuccessAsync(
                $"配方保存成功！\n\n配方名称: {recipeName}\n保存时间: {DateTime.Now:yyyy-MM-dd HH:mm:ss}",
                "保存成功"
            );

            return true;
        }
        catch (Exception ex)
        {
            await MessageDialogExtensions.ShowErrorAsync(
                $"保存配方时发生错误！\n\n配方名称: {recipeName}\n错误信息: {ex.Message}\n\n请联系技术支持",
                "保存失败"
            );
            return false;
        }
    }
}

