using DiskSortMachine.APP.Models;
using DiskSortMachine.APP.Models.Enums;
using DiskSortMachine.APP.Services;
using ZC;

namespace DiskSortMachine.APP.Views.Curves;

/// <summary>
/// 报警功能使用示例
/// 演示如何在应用中记录和查询报警
/// </summary>
public class AlarmUsageExample
{
    private readonly AlarmService _alarmService;

    public AlarmUsageExample(AlarmService alarmService)
    {
        _alarmService = alarmService;
    }

    /// <summary>
    /// 示例1: 记录各种类型的报警
    /// </summary>
    public async Task Example1_LogAlarmsAsync()
    {
        // 系统报警 - 资源不足
        await _alarmService.LogAlarmAsync(
            AlarmType.系统报警,
            "系统内存使用率达到 92%，建议关闭部分应用",
            alarmLevel: 2
        );

        // 设备报警 - 温度异常
        await _alarmService.LogAlarmAsync(
            AlarmType.设备报警,
            "压力传感器01温度过高：88℃（正常范围：20-70℃）",
            alarmLevel: 3
        );

        // 工艺报警 - 参数超限
        await _alarmService.LogAlarmAsync(
            AlarmType.工艺报警,
            "产品A压装位移超出范围：12.5mm（标准：10±2mm）",
            alarmLevel: 3
        );

        // 质量报警 - 不良率过高
        await _alarmService.LogAlarmAsync(
            AlarmType.质量报警,
            "最近100件产品不良率达到 8.5%，超过阈值 5%",
            alarmLevel: 4  // 严重报警
        );

        // 通信报警 - 连接失败
        await _alarmService.LogAlarmAsync(
            AlarmType.通信报警,
            "PLC通信断开，尝试重连失败（192.168.1.100）",
            alarmLevel: 4
        );

        // 安全报警 - 急停触发
        await _alarmService.LogAlarmAsync(
            AlarmType.安全报警,
            "急停按钮被按下，设备已停止运行",
            alarmLevel: 4
        );
    }

    /// <summary>
    /// 示例2: 批量记录报警
    /// </summary>
    public async Task Example2_BatchLogAlarmsAsync()
    {
        var alarms = new List<AlarmRecord>
        {
            new AlarmRecord
            {
                AlarmTime = DateTime.Now,
                AlarmDateStr = DateTime.Now.ToString("yyyy-MM-dd"),
                AlarmType = AlarmType.设备报警,
                AlarmMessage = "电机01过载保护触发",
                AlarmLevel = 3
            },
            new AlarmRecord
            {
                AlarmTime = DateTime.Now,
                AlarmDateStr = DateTime.Now.ToString("yyyy-MM-dd"),
                AlarmType = AlarmType.设备报警,
                AlarmMessage = "气压不足：0.4MPa（正常：0.5-0.7MPa）",
                AlarmLevel = 2
            }
        };

        await _alarmService.SaveAlarmsAsync(alarms);
    }

    /// <summary>
    /// 示例3: 查询今日所有报警
    /// </summary>
    public async Task<List<AlarmRecord>> Example3_GetTodayAlarmsAsync()
    {
        var today = DateTime.Now.Date;
        var tomorrow = today.AddDays(1);

        var alarms = await _alarmService.GetAlarmsAsync(
            a => a.AlarmTime >= today && a.AlarmTime < tomorrow
        );

        Console.WriteLine($"今日共有 {alarms.Count} 条报警");
        return alarms;
    }

    /// <summary>
    /// 示例4: 查询未处理的高级别报警
    /// </summary>
    public async Task<List<AlarmRecord>> Example4_GetCriticalUnhandledAlarmsAsync()
    {
        var alarms = await _alarmService.GetAlarmsAsync(
            a => a.IsHandled == false && a.AlarmLevel >= 3
        );

        Console.WriteLine($"当前有 {alarms.Count} 条未处理的高级别报警");
        
        foreach (var alarm in alarms)
        {
            Console.WriteLine($"[{alarm.AlarmType}] {alarm.AlarmMessage}");
        }

        return alarms;
    }

    /// <summary>
    /// 示例5: 查询特定类型的报警
    /// </summary>
    public async Task<List<AlarmRecord>> Example5_GetAlarmsByTypeAsync(AlarmType type)
    {
        var startDate = DateTime.Now.AddDays(-7); // 最近7天
        
        var alarms = await _alarmService.GetAlarmsAsync(
            a => a.AlarmType == type && a.AlarmTime >= startDate
        );

        Console.WriteLine($"最近7天的 {type} 共有 {alarms.Count} 条");
        return alarms;
    }

    /// <summary>
    /// 示例6: 处理报警
    /// </summary>
    public async Task Example6_HandleAlarmAsync(int alarmId)
    {
        var result = await _alarmService.MarkAsHandledAsync(
            alarmId,
            handlePerson: "操作员A",
            remark: "已检查设备，问题已解决，设备恢复正常运行"
        );

        if (result.IsOk())
        {
            Console.WriteLine($"报警 {alarmId} 已标记为处理完成");
        }
        else
        {
            Console.WriteLine($"处理失败: {result.Message}");
        }
    }

    /// <summary>
    /// 示例7: 获取未处理报警统计
    /// </summary>
    public async Task Example7_GetUnhandledStatisticsAsync()
    {
        // 总未处理数量
        int totalUnhandled = await _alarmService.GetUnhandledCountAsync();
        Console.WriteLine($"未处理报警总数: {totalUnhandled}");

        // 按类型统计
        foreach (AlarmType type in Enum.GetValues(typeof(AlarmType)))
        {
            var alarms = await _alarmService.GetAlarmsAsync(
                a => a.AlarmType == type && a.IsHandled == false
            );
            
            if (alarms.Count > 0)
            {
                Console.WriteLine($"  - {type}: {alarms.Count} 条");
            }
        }

        // 按级别统计
        for (int level = 1; level <= 4; level++)
        {
            var alarms = await _alarmService.GetAlarmsAsync(
                a => a.AlarmLevel == level && a.IsHandled == false
            );
            
            if (alarms.Count > 0)
            {
                string levelName = level switch
                {
                    1 => "低",
                    2 => "中",
                    3 => "高",
                    4 => "严重",
                    _ => "未知"
                };
                Console.WriteLine($"  - 级别{level}({levelName}): {alarms.Count} 条");
            }
        }
    }

    /// <summary>
    /// 示例8: 清理历史报警（保留最近30天）
    /// </summary>
    public async Task Example8_CleanOldAlarmsAsync()
    {
        var cutoffDate = DateTime.Now.AddDays(-30);
        
        var result = await _alarmService.DeleteAlarmsByDateAsync(cutoffDate);
        
        if (result.IsOk())
        {
            Console.WriteLine($"已清理 {cutoffDate:yyyy-MM-dd} 之前的报警记录");
        }
    }

    /// <summary>
    /// 示例9: 模拟设备监控自动报警
    /// </summary>
    public async Task Example9_DeviceMonitoringSimulationAsync()
    {
        // 模拟设备参数
        double temperature = 85.5;
        double pressure = 0.65;
        double vibration = 2.3;

        // 温度检查
        if (temperature > 80)
        {
            await _alarmService.LogAlarmAsync(
                AlarmType.设备报警,
                $"设备温度过高: {temperature}℃",
                alarmLevel: temperature > 90 ? 4 : 3
            );
        }

        // 压力检查
        if (pressure < 0.5 || pressure > 0.7)
        {
            await _alarmService.LogAlarmAsync(
                AlarmType.设备报警,
                $"气压异常: {pressure}MPa（标准：0.5-0.7MPa）",
                alarmLevel: 2
            );
        }

        // 振动检查
        if (vibration > 2.0)
        {
            await _alarmService.LogAlarmAsync(
                AlarmType.设备报警,
                $"设备振动过大: {vibration}mm/s",
                alarmLevel: 3
            );
        }
    }

    /// <summary>
    /// 示例10: 模拟质量检测自动报警
    /// </summary>
    public async Task Example10_QualityCheckSimulationAsync(
        string productPN,
        double actualValue,
        double standardValue,
        double tolerance)
    {
        double deviation = Math.Abs(actualValue - standardValue);
        double deviationPercent = (deviation / standardValue) * 100;

        if (deviation > tolerance)
        {
            // 根据偏差程度确定报警级别
            int alarmLevel = deviationPercent switch
            {
                > 20 => 4,  // 偏差超过20% - 严重
                > 10 => 3,  // 偏差超过10% - 高
                > 5 => 2,   // 偏差超过5% - 中
                _ => 1      // 其他 - 低
            };

            await _alarmService.LogAlarmAsync(
                AlarmType.质量报警,
                $"产品 {productPN} 参数超差: 实测值 {actualValue:F2}，" +
                $"标准值 {standardValue:F2}±{tolerance:F2}，" +
                $"偏差 {deviationPercent:F1}%",
                alarmLevel: alarmLevel
            );
        }
    }

    /// <summary>
    /// 示例11: 在异常捕获中记录报警
    /// </summary>
    public async Task Example11_ExceptionHandlingWithAlarmAsync()
    {
        try
        {
            // 某些可能出错的操作
            await SomeRiskyOperationAsync();
        }
        catch (TimeoutException ex)
        {
            await _alarmService.LogAlarmAsync(
                AlarmType.通信报警,
                $"操作超时: {ex.Message}",
                alarmLevel: 2
            );
        }
        catch (InvalidOperationException ex)
        {
            await _alarmService.LogAlarmAsync(
                AlarmType.系统报警,
                $"操作失败: {ex.Message}",
                alarmLevel: 3
            );
        }
        catch (Exception ex)
        {
            await _alarmService.LogAlarmAsync(
                AlarmType.系统报警,
                $"未知错误: {ex.GetType().Name} - {ex.Message}",
                alarmLevel: 4
            );
        }
    }

    /// <summary>
    /// 示例12: 定期报警检查任务
    /// </summary>
    public async Task Example12_PeriodicAlarmCheckAsync()
    {
        // 检查是否有长时间未处理的高级别报警
        var twoDaysAgo = DateTime.Now.AddDays(-2);
        
        var oldCriticalAlarms = await _alarmService.GetAlarmsAsync(
            a => a.IsHandled == false 
                && a.AlarmLevel >= 3 
                && a.AlarmTime < twoDaysAgo
        );

        if (oldCriticalAlarms.Count > 0)
        {
            Console.WriteLine($"⚠️ 警告：有 {oldCriticalAlarms.Count} 条高级别报警超过2天未处理！");
            
            // 可以发送通知或者升级报警
            await _alarmService.LogAlarmAsync(
                AlarmType.系统报警,
                $"报警管理提醒：有 {oldCriticalAlarms.Count} 条高级别报警超过2天未处理",
                alarmLevel: 3
            );
        }
    }

    // 模拟一个可能出错的操作
    private async Task SomeRiskyOperationAsync()
    {
        await Task.Delay(100);
        // 模拟操作...
    }
}

