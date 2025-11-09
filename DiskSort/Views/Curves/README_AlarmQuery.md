# 报警查询记录功能使用说明

## 功能概述

报警查询记录功能提供了完整的报警记录管理和查询功能，包括：
- 按时间范围查询报警
- 按报警类型筛选
- 按报警信息关键字搜索
- 快捷时间查询（今日、昨日、本周）
- 处理状态筛选
- 数据分页显示
- Excel导出功能

## 文件结构

```
DiskSort/
├── Models/
│   ├── AlarmRecord.cs              # 报警记录数据模型
│   └── Enums/
│       └── AlarmType.cs            # 报警类型枚举
├── Serives/
│   └── AlarmService.cs             # 报警服务（数据库操作）
└── Views/Curves/
    ├── AlarmRecordViewModel.cs     # ViewModel
    ├── AlarmRecordQueryPage.axaml  # 界面XAML
    └── AlarmRecordQueryPage.axaml.cs # Code-behind
```

## 数据模型

### AlarmRecord 报警记录

| 字段名 | 类型 | 说明 |
|--------|------|------|
| ID | int | 主键，自增 |
| AlarmDateStr | string | 报警日期字符串(yyyy-MM-dd) |
| AlarmTime | DateTime | 报警时间 |
| AlarmMessage | string | 报警信息 |
| AlarmType | AlarmType | 报警类型（枚举） |
| AlarmLevel | int | 报警级别（1-低，2-中，3-高，4-严重） |
| IsHandled | bool | 是否已处理 |
| HandleTime | DateTime? | 处理时间 |
| HandlePerson | string | 处理人 |
| HandleRemark | string | 处理备注 |
| CreateTime | DateTime | 创建时间 |

### AlarmType 报警类型

- **系统报警** (0): 系统级别的报警
- **设备报警** (1): 设备故障或异常
- **工艺报警** (2): 工艺流程相关
- **质量报警** (3): 产品质量问题
- **通信报警** (4): 通信故障
- **安全报警** (5): 安全相关警报
- **其他报警** (99): 其他类型

## 使用方法

### 1. 数据库初始化

首次使用前，需要确保数据库表已创建。SqlSugar会自动创建表，或者手动执行：

```csharp
// 在应用启动时执行
var dbClient = App.Core.IOC.Get<ISqlSugarClient>();
dbClient.CodeFirst.InitTables<AlarmRecord>();
```

### 2. 记录报警

使用 `AlarmService` 记录报警：

```csharp
// 方式1: 使用便捷方法
var alarmService = App.Core.IOC.Get<AlarmService>();
await alarmService.LogAlarmAsync(
    AlarmType.设备报警,
    "设备01温度过高：85℃",
    alarmLevel: 3
);

// 方式2: 创建完整的报警对象
var alarm = new AlarmRecord
{
    AlarmTime = DateTime.Now,
    AlarmDateStr = DateTime.Now.ToString("yyyy-MM-dd"),
    AlarmType = AlarmType.系统报警,
    AlarmMessage = "系统内存使用率超过90%",
    AlarmLevel = 2,
    IsHandled = false
};
await alarmService.SaveAlarmAsync(alarm);
```

### 3. 查询报警

#### 在界面中查询

1. **时间范围查询**
   - 设置起始时间和结束时间
   - 点击"🔍 查询"按钮

2. **快捷查询**
   - 点击"今日"按钮：查询今天的报警
   - 点击"昨日"按钮：查询昨天的报警
   - 点击"本周"按钮：查询本周的报警

3. **特定日期查询**
   - 在"选择日期"中选择日期
   - 点击"🔍 查询"按钮
   - 将查询该日期全天的报警记录

4. **高级筛选**
   - 报警类型：下拉选择特定类型
   - 报警信息：输入关键字模糊搜索
   - 处理状态：勾选"仅显示已处理"或"仅显示未处理"

5. **重置和清空**
   - "🔄 重置"：重置所有筛选条件
   - "🧹 清空"：清空查询结果

6. **导出Excel**
   - 点击"📤 导出"按钮
   - 选择保存路径
   - Excel文件会根据报警级别自动着色

#### 代码中查询

```csharp
var alarmService = App.Core.IOC.Get<AlarmService>();

// 查询未处理的报警
var unhandledAlarms = await alarmService.GetAlarmsAsync(a => a.IsHandled == false);

// 查询指定日期的报警
var date = DateTime.Parse("2025-10-26");
var alarms = await alarmService.GetAlarmsAsync(
    a => a.AlarmDateStr == "2025-10-26"
);

// 查询高级别报警
var criticalAlarms = await alarmService.GetAlarmsAsync(
    a => a.AlarmLevel >= 3 && a.IsHandled == false
);

// 获取未处理报警数量
int count = await alarmService.GetUnhandledCountAsync();
```

### 4. 处理报警

```csharp
var alarmService = App.Core.IOC.Get<AlarmService>();

// 标记报警为已处理
await alarmService.MarkAsHandledAsync(
    alarmId: 123,
    handlePerson: "张三",
    remark: "已检查设备，温度恢复正常"
);
```

### 5. 删除报警

```csharp
var alarmService = App.Core.IOC.Get<AlarmService>();

// 删除单个报警
await alarmService.DeleteAlarmAsync(alarmId: 123);

// 删除30天前的报警记录
var date = DateTime.Now.AddDays(-30);
await alarmService.DeleteAlarmsByDateAsync(date);
```

## 界面特性

### 1. 友好的视觉设计
- 清晰的区域划分（标题、筛选、数据、分页）
- 柔和的配色方案
- 图标化的按钮
- 处理状态彩色标签（绿色=已处理，红色=未处理）

### 2. 快捷操作
- 快速时间查询按钮
- 处理状态快速筛选
- 一键重置所有条件

### 3. 数据表格
- 自动列宽调整
- 可排序的列
- 冻结首列
- 横向和纵向滚动

### 4. 分页功能
- 可调整每页显示数量
- 首页、上一页、下一页、末页导航
- 显示总页数和总记录数

### 5. Excel导出
- 保留所有字段信息
- 根据报警级别自动着色
  - 严重(4级)：浅粉色
  - 高(3级)：浅黄色
  - 其他：白色
- 自动调整列宽
- 包含边框和表头样式

## 集成到应用

### 1. 注册服务（如果需要）

在 IoC 容器中注册 AlarmService（如果尚未注册）：

```csharp
// 在启动配置中
services.AddSingleton<AlarmService>();
```

### 2. 添加导航菜单

在主窗口或导航菜单中添加入口：

```xml
<MenuItem Header="报警查询" Click="OnAlarmQueryClick" />
```

```csharp
private void OnAlarmQueryClick(object sender, RoutedEventArgs e)
{
    var page = App.Core.IOC.Get<AlarmRecordQueryPage>();
    // 显示页面的代码...
}
```

### 3. 自动记录报警

在需要记录报警的地方调用：

```csharp
private async Task OnDeviceErrorAsync(string errorMessage)
{
    var alarmService = App.Core.IOC.Get<AlarmService>();
    await alarmService.LogAlarmAsync(
        AlarmType.设备报警,
        errorMessage,
        alarmLevel: 3  // 高级别
    );
    
    // 其他处理...
}
```

## 注意事项

1. **时间格式**：AlarmDateStr 必须使用 "yyyy-MM-dd" 格式
2. **级别定义**：建议统一使用 1-低，2-中，3-高，4-严重
3. **数据库性能**：定期清理历史报警数据，避免表过大
4. **并发处理**：使用异步方法避免UI阻塞

## 扩展建议

1. **实时报警通知**：集成 SignalR 或消息队列实现实时推送
2. **报警统计**：添加报警趋势图表和统计分析
3. **报警规则**：配置报警阈值和自动触发条件
4. **多语言支持**：添加国际化支持
5. **报警声音**：高级别报警时播放提示音
6. **移动端支持**：开发手机端报警查看应用

## 技术栈

- **UI框架**: Avalonia UI
- **MVVM**: CommunityToolkit.Mvvm
- **ORM**: SqlSugar
- **Excel导出**: ClosedXML
- **IoC**: 自定义 ZC.IOC

## 更新日志

### v1.0.0 (2025-10-26)
- ✅ 初始版本发布
- ✅ 完整的CRUD功能
- ✅ 多条件查询和筛选
- ✅ 分页显示
- ✅ Excel导出
- ✅ 友好的UI设计


