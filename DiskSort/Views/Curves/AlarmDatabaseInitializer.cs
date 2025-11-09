using DiskSortMachine.APP.Models;
using DiskSortMachine.APP.Models.Enums;
using SqlSugar;
using System.Diagnostics;

namespace DiskSortMachine.APP.Views.Curves;

/// <summary>
/// 报警数据库初始化器
/// 用于创建数据库表和生成测试数据
/// </summary>
public class AlarmDatabaseInitializer
{
    private readonly ISqlSugarClient _dbClient;

    public AlarmDatabaseInitializer(ISqlSugarClient dbClient)
    {
        _dbClient = dbClient;
    }

    /// <summary>
    /// 初始化数据库表
    /// </summary>
    public void InitializeDatabase()
    {
        try
        {
            Console.WriteLine("开始初始化报警数据库表...");
            
            // 创建报警记录表
            _dbClient.CodeFirst.InitTables<AlarmRecord>();
            
            Console.WriteLine("✅ 报警数据库表初始化成功！");
            Console.WriteLine($"   表名: AlarmRecords");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"❌ 数据库初始化失败: {ex.Message}");
            throw;
        }
    }

    /// <summary>
    /// 删除并重建表（谨慎使用！会清空所有数据）
    /// </summary>
    public void ResetDatabase()
    {
        try
        {
            Console.WriteLine("⚠️ 警告：即将删除报警数据库表并重建...");
            
            // 删除表
            if (_dbClient.DbMaintenance.IsAnyTable("AlarmRecords", false))
            {
                _dbClient.DbMaintenance.DropTable<AlarmRecord>();
                Console.WriteLine("   已删除旧表");
            }
            
            // 重新创建
            _dbClient.CodeFirst.InitTables<AlarmRecord>();
            
            Console.WriteLine("✅ 数据库表重建成功！");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"❌ 数据库重建失败: {ex.Message}");
            throw;
        }
    }

    /// <summary>
    /// 生成测试数据
    /// </summary>
    /// <param name="count">生成的记录数量</param>
    public async Task GenerateTestDataAsync(int count = 50)
    {
        try
        {
            Console.WriteLine($"开始生成 {count} 条测试报警记录...");
            
            var random = new Random();
            var testData = new List<AlarmRecord>();
            var now = DateTime.Now;

            var alarmMessages = new Dictionary<AlarmType, List<string>>
            {
                [AlarmType.系统报警] = new()
                {
                    "系统内存使用率超过 90%",
                    "CPU温度过高：82℃",
                    "硬盘空间不足，剩余 5%",
                    "系统服务异常停止",
                    "数据库连接池耗尽"
                },
                [AlarmType.设备报警] = new()
                {
                    "压力传感器01读数异常：0.85MPa",
                    "电机02过载保护触发",
                    "气缸动作超时：位置3",
                    "温度传感器04失联",
                    "伺服驱动器报警：A.040"
                },
                [AlarmType.工艺报警] = new()
                {
                    "压装位移超限：12.8mm（标准：10±2mm）",
                    "压力峰值过低：45N（标准：50±10N）",
                    "工序时间超时：8.5s（标准：≤8s）",
                    "产品定位偏差：0.8mm（标准：≤0.5mm）",
                    "压装速度异常：15mm/s（标准：10±3mm/s）"
                },
                [AlarmType.质量报警] = new()
                {
                    "最近100件产品不良率：8.5%（阈值：5%）",
                    "连续3件产品NG",
                    "产品尺寸超差：实测10.5mm（标准：10±0.3mm）",
                    "压装曲线异常，可能存在质量风险",
                    "关键参数Cpk值低于1.33"
                },
                [AlarmType.通信报警] = new()
                {
                    "PLC通信中断：192.168.1.100",
                    "扫码器连接失败",
                    "数据上传MES超时",
                    "条码打印机离线",
                    "MQTT服务器连接断开"
                },
                [AlarmType.安全报警] = new()
                {
                    "急停按钮被按下",
                    "安全门开启，设备已停止",
                    "光栅被遮挡",
                    "双手按钮检测异常",
                    "安全继电器故障"
                },
                [AlarmType.其他报警] = new()
                {
                    "未知报警信号",
                    "用户手动触发测试报警",
                    "系统自检发现异常",
                    "配置文件加载失败"
                }
            };

            for (int i = 0; i < count; i++)
            {
                // 随机选择报警类型
                var alarmTypes = Enum.GetValues<AlarmType>();
                var alarmType = alarmTypes[random.Next(alarmTypes.Length)];

                // 随机选择该类型的报警信息
                var messages = alarmMessages[alarmType];
                var message = messages[random.Next(messages.Count)];

                // 随机时间（最近30天内）
                var daysAgo = random.Next(0, 30);
                var hoursAgo = random.Next(0, 24);
                var minutesAgo = random.Next(0, 60);
                var alarmTime = now.AddDays(-daysAgo).AddHours(-hoursAgo).AddMinutes(-minutesAgo);

                // 随机报警级别（1-4，级别越高出现概率越低）
                var levelRandom = random.Next(1, 101);
                int alarmLevel = levelRandom switch
                {
                    >= 90 => 4,  // 10% 严重
                    >= 70 => 3,  // 20% 高
                    >= 30 => 2,  // 40% 中
                    _ => 1       // 30% 低
                };

                // 70%的概率已处理
                bool isHandled = random.Next(100) < 70;

                var alarm = new AlarmRecord
                {
                    AlarmTime = alarmTime,
                    AlarmDateStr = alarmTime.ToString("yyyy-MM-dd"),
                    AlarmType = alarmType,
                    AlarmMessage = message,
                    AlarmLevel = alarmLevel,
                    IsHandled = isHandled,
                    CreateTime = alarmTime
                };

                // 如果已处理，添加处理信息
                if (isHandled)
                {
                    var handleDelay = random.Next(10, 120); // 10-120分钟后处理
                    alarm.HandleTime = alarmTime.AddMinutes(handleDelay);
                    alarm.HandlePerson = GetRandomPerson(random);
                    alarm.HandleRemark = GetRandomRemark(random, alarmType);
                }

                testData.Add(alarm);
            }

            // 批量插入
            await _dbClient.Insertable(testData).ExecuteCommandAsync();

            Console.WriteLine($"✅ 成功生成 {count} 条测试数据！");
            Console.WriteLine($"   时间范围: {now.AddDays(-30):yyyy-MM-dd} 至 {now:yyyy-MM-dd}");
            
            // 统计信息
            var handled = testData.Count(a => a.IsHandled);
            var unhandled = testData.Count(a => !a.IsHandled);
            Console.WriteLine($"   已处理: {handled} 条");
            Console.WriteLine($"   未处理: {unhandled} 条");
            
            foreach (AlarmType type in Enum.GetValues<AlarmType>())
            {
                var typeCount = testData.Count(a => a.AlarmType == type);
                if (typeCount > 0)
                {
                    Console.WriteLine($"   {type}: {typeCount} 条");
                }
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"❌ 生成测试数据失败: {ex.Message}");
            throw;
        }
    }

    /// <summary>
    /// 清空所有报警记录（谨慎使用！）
    /// </summary>
    public async Task ClearAllAlarmsAsync()
    {
        try
        {
            Console.WriteLine("⚠️ 警告：即将清空所有报警记录...");
            
            var count = await _dbClient.Deleteable<AlarmRecord>().ExecuteCommandAsync();
            
            Console.WriteLine($"✅ 已清空 {count} 条报警记录");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"❌ 清空数据失败: {ex.Message}");
            throw;
        }
    }

    /// <summary>
    /// 获取数据库统计信息
    /// </summary>
    public async Task ShowStatisticsAsync()
    {
        try
        {
            Console.WriteLine("📊 报警数据库统计信息");
            Console.WriteLine("━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━");

            var totalCount = await _dbClient.Queryable<AlarmRecord>().CountAsync();
            Console.WriteLine($"总记录数: {totalCount}");

            if (totalCount == 0)
            {
                Console.WriteLine("数据库为空");
                return;
            }

            // 按处理状态统计
            var handledCount = await _dbClient.Queryable<AlarmRecord>()
                .Where(a => a.IsHandled == true).CountAsync();
            var unhandledCount = totalCount - handledCount;
            Console.WriteLine($"\n处理状态:");
            Console.WriteLine($"  已处理: {handledCount} ({handledCount * 100.0 / totalCount:F1}%)");
            Console.WriteLine($"  未处理: {unhandledCount} ({unhandledCount * 100.0 / totalCount:F1}%)");

            // 按类型统计
            Console.WriteLine($"\n按类型统计:");
            foreach (AlarmType type in Enum.GetValues<AlarmType>())
            {
                var typeCount = await _dbClient.Queryable<AlarmRecord>()
                    .Where(a => a.AlarmType == type).CountAsync();
                if (typeCount > 0)
                {
                    Console.WriteLine($"  {type}: {typeCount}");
                }
            }

            // 按级别统计
            Console.WriteLine($"\n按级别统计:");
            for (int level = 1; level <= 4; level++)
            {
                var levelCount = await _dbClient.Queryable<AlarmRecord>()
                    .Where(a => a.AlarmLevel == level).CountAsync();
                if (levelCount > 0)
                {
                    string levelName = level switch
                    {
                        1 => "低",
                        2 => "中",
                        3 => "高",
                        4 => "严重",
                        _ => "未知"
                    };
                    Console.WriteLine($"  级别{level}({levelName}): {levelCount}");
                }
            }

            // 时间范围
            var firstAlarm = await _dbClient.Queryable<AlarmRecord>()
                .OrderBy(a => a.AlarmTime).FirstAsync();
            var lastAlarm = await _dbClient.Queryable<AlarmRecord>()
                .OrderByDescending(a => a.AlarmTime).FirstAsync();
            
            if (firstAlarm != null && lastAlarm != null)
            {
                Console.WriteLine($"\n时间范围:");
                Console.WriteLine($"  最早: {firstAlarm.AlarmTime:yyyy-MM-dd HH:mm:ss}");
                Console.WriteLine($"  最晚: {lastAlarm.AlarmTime:yyyy-MM-dd HH:mm:ss}");
            }

            Console.WriteLine("━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"❌ 获取统计信息失败: {ex.Message}");
        }
    }

    // 辅助方法：随机获取处理人
    private string GetRandomPerson(Random random)
    {
        var persons = new[] { "张三", "李四", "王五", "赵六", "操作员A", "操作员B", "工程师C", "技术员D" };
        return persons[random.Next(persons.Length)];
    }

    // 辅助方法：根据报警类型获取随机处理备注
    private string GetRandomRemark(Random random, AlarmType type)
    {
        var remarks = type switch
        {
            AlarmType.系统报警 => new[]
            {
                "已重启相关服务，系统恢复正常",
                "释放内存后问题解决",
                "清理临时文件，系统性能恢复",
                "调整系统参数后正常"
            },
            AlarmType.设备报警 => new[]
            {
                "已检查设备，问题已解决",
                "更换传感器后正常",
                "调整气压参数，设备恢复",
                "重启设备后正常运行",
                "通知维修人员处理"
            },
            AlarmType.工艺报警 => new[]
            {
                "调整工艺参数后正常",
                "重新校准设备",
                "更换工装夹具",
                "调整压装速度和压力"
            },
            AlarmType.质量报警 => new[]
            {
                "已暂停生产，质检确认",
                "调整参数，加强过程监控",
                "不良品已隔离，原因分析中",
                "已调整工艺，持续观察"
            },
            AlarmType.通信报警 => new[]
            {
                "网络恢复，通信正常",
                "重新配置通信参数",
                "更换网线后连接正常",
                "重启设备后通信恢复"
            },
            AlarmType.安全报警 => new[]
            {
                "确认安全后复位继续",
                "检查安全装置正常",
                "安全隐患已排除",
                "已通知安全负责人"
            },
            _ => new[]
            {
                "问题已处理",
                "已确认并解决",
                "正常"
            }
        };

        return remarks[random.Next(remarks.Length)];
    }
}


