# 数据采集平台 - 日志使用指南

## 日志框架

数据采集平台使用项目现有的日志框架：
- **日志类型**: `AppLogger` (来自 `INET.Tools`)
- **底层框架**: NLog
- **配置文件**: `Assets/Configs/NLog.config`

## 获取Logger实例

### 方式1: 通过依赖注入（推荐）

```csharp
using INET.Tools;
using ZC.IOC;

public class MyService
{
    private readonly AppLogger _logger;

    public MyService(
        [Inject(Name = "MyService")] AppLogger logger)
    {
        _logger = logger;
    }
}
```

### 方式2: 通过App.Core.GetLogger

```csharp
using INET.Tools;

public class MyService
{
    private readonly AppLogger _logger;

    public MyService()
    {
        _logger = (AppLogger)App.Core.GetLogger("MyService");
    }
}
```

**推荐使用方式1（依赖注入）**，因为：
- 更符合依赖注入原则
- 便于单元测试
- 与项目其他服务保持一致

## 日志API

AppLogger提供以下日志方法：

### 1. Info - 信息日志
```csharp
_logger.Info("系统启动成功");
_logger.Info($"PLC连接成功: {plcName} @ {ipAddress}");
```

### 2. Warn - 警告日志
```csharp
_logger.Warn("配置文件不存在，使用默认配置");
_logger.Warn($"PLC [{plcName}] 连接超时，将重试");
```

### 3. Error - 错误日志
```csharp
// 简单错误消息
_logger.Error("数据库连接失败");

// 带异常的错误日志
try
{
    // 操作
}
catch (Exception ex)
{
    _logger.Error(ex, "操作失败");
    // 或
    _logger.Error(ex);
}

// 带格式化消息和异常
_logger.Error(ex, $"加载配置失败: {filePath}");
```

### 4. Debug - 调试日志
```csharp
_logger.Debug("进入方法: ProcessData");
_logger.Debug($"变量值: count={count}, status={status}");
```

## 日志级别

日志级别从低到高：
1. **Debug**: 详细的调试信息
2. **Info**: 一般信息，记录重要操作
3. **Warn**: 警告信息，可能的问题
4. **Error**: 错误信息，需要关注的问题

## 日志配置

### NLog配置文件位置
`Assets/Configs/NLog.config`

### 数据采集平台日志规则

```xml
<!-- 数据采集平台日志 -->
<logger name="DiskSortMachine.APP.DataCollection.*" minlevel="Debug" writeTo="DataCollectionFile" />
<logger name="PlcDataCollection" minlevel="Info" writeTo="DataCollectionFile,ImportantToFile" />
<logger name="AlarmCollector" minlevel="Info" writeTo="DataCollectionFile,ImportantToFile" />
<logger name="MesUpload" minlevel="Info" writeTo="DataCollectionFile,ImportantToFile" />
```

### 日志输出位置

1. **数据采集专用日志**
   - 路径: `AppData/Logs/DataCollection/YYMMDD.log.txt`
   - 内容: 所有数据采集相关日志
   - 级别: Debug及以上

2. **重要事件日志**
   - 路径: `AppData/Logs/Core/{logger}/{logger}-YYMMDD.log.txt`
   - 内容: 重要服务日志（PlcDataCollection、AlarmCollector、MesUpload）
   - 级别: Info及以上

3. **控制台输出**
   - 所有日志都会输出到控制台
   - 带颜色高亮（Error=红色，Warn=黄色，Debug=灰色）

4. **UI日志**
   - 所有日志都会发送到UI日志控件
   - 可在界面上实时查看

## 日志命名规范

### Logger名称建议

- **服务类**: 使用类名作为logger名称
  ```csharp
  _logger = (AppLogger)App.Core.GetLogger("AlarmCollectorService");
  ```

- **配置加载器**: 使用描述性名称
  ```csharp
  _logger = (AppLogger)App.Core.GetLogger("DataCollectionConfigLoader");
  ```

- **工具类**: 使用类名
  ```csharp
  _logger = (AppLogger)App.Core.GetLogger("AddressParser");
  ```

- **特殊服务**: 使用简短标识
  ```csharp
  _logger = (AppLogger)App.Core.GetLogger("PlcDataCollection");
  _logger = (AppLogger)App.Core.GetLogger("AlarmCollector");
  _logger = (AppLogger)App.Core.GetLogger("MesUpload");
  ```

## 日志最佳实践

### 1. 记录关键操作
```csharp
_logger.Info("开始采集PLC报警数据");
_logger.Info($"PLC [{plcName}] 连接成功");
_logger.Info($"检测到报警变化: {alarmCode} - {description}");
```

### 2. 记录错误和异常
```csharp
try
{
    await ConnectToPlcAsync();
}
catch (Exception ex)
{
    _logger.Error(ex, $"PLC [{plcName}] 连接失败");
    // 继续处理或重新抛出
}
```

### 3. 使用适当的日志级别
```csharp
// Debug: 详细的调试信息
_logger.Debug($"读取地址: {address}, 值: {value}");

// Info: 正常操作
_logger.Info("报警数据采集完成");

// Warn: 可恢复的问题
_logger.Warn("MES服务暂时不可用，将重试");

// Error: 需要关注的错误
_logger.Error(ex, "数据库写入失败");
```

### 4. 包含上下文信息
```csharp
// 好的日志
_logger.Info($"PLC [{plcName}] 扫描周期: {elapsed}ms, 报警数: {alarmCount}");

// 不好的日志
_logger.Info("扫描完成");
```

### 5. 避免敏感信息
```csharp
// 不要记录密码、密钥等敏感信息
_logger.Info($"连接到MES: {mesUrl}"); // ✓
_logger.Info($"MES密码: {password}"); // ✗
```

## 日志文件管理

### 自动归档
- 单个日志文件超过10MB自动归档
- 归档文件命名: `YYMMDD-#####.log.txt`
- 按序号递增

### 日志清理
- 建议定期清理旧日志文件
- 可保留最近30天的日志
- 重要日志可长期保留

## 故障排查

### 查看日志
1. 打开 `AppData/Logs/DataCollection/` 目录
2. 找到对应日期的日志文件
3. 搜索错误关键字：`ERROR`、`Exception`、`失败`

### 常见问题

**问题1: 日志文件不存在**
- 检查NLog配置文件是否正确
- 确认程序有写入权限
- 查看 `AppData/Log/NLogInternal.txt` 内部日志

**问题2: 日志级别不对**
- 检查NLog.config中的minlevel设置
- Debug日志需要设置 `minlevel="Debug"`

**问题3: 日志没有输出**
- 确认Logger名称与NLog规则匹配
- 检查日志目标是否正确配置

## 示例代码

### 完整的服务类日志使用

```csharp
using INET.Tools;
using ZC.IOC;

namespace DiskSortMachine.APP.DataCollection.Services;

public class AlarmCollectorService
{
    private readonly AppLogger _logger;
    private readonly PlcConnectionPool _connectionPool;

    public AlarmCollectorService(
        [Inject(Name = "AlarmCollector")] AppLogger logger,
        PlcConnectionPool connectionPool)
    {
        _logger = logger;
        _connectionPool = connectionPool;
    }

    public async Task StartAsync()
    {
        _logger.Info("报警采集服务启动");

        try
        {
            foreach (var plcName in _connectionPool.GetPlcNames())
            {
                _logger.Info($"启动PLC [{plcName}] 采集任务");
                _ = Task.Run(() => CollectAlarmsAsync(plcName));
            }

            _logger.Info("所有PLC采集任务已启动");
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "启动报警采集服务失败");
            throw;
        }
    }

    private async Task CollectAlarmsAsync(string plcName)
    {
        _logger.Debug($"PLC [{plcName}] 采集循环开始");

        while (true)
        {
            try
            {
                var alarms = await ReadAlarmsAsync(plcName);
                _logger.Debug($"PLC [{plcName}] 读取到 {alarms.Count} 个报警");

                // 处理报警...
            }
            catch (Exception ex)
            {
                _logger.Error(ex, $"PLC [{plcName}] 采集失败");
                await Task.Delay(5000); // 等待后重试
            }
        }
    }

    private async Task<List<Alarm>> ReadAlarmsAsync(string plcName)
    {
        _logger.Debug($"开始读取PLC [{plcName}] 报警数据");
        
        // 读取逻辑...
        
        return new List<Alarm>();
    }
}
```

## 总结

- 使用 `[Inject(Name = "LoggerName")] AppLogger logger` 依赖注入获取logger实例（推荐）
- 或使用 `App.Core.GetLogger("LoggerName")` 直接获取
- 使用 `Info`、`Warn`、`Error`、`Debug` 方法记录日志
- 日志会自动输出到文件、控制台和UI
- 遵循日志命名规范和最佳实践
- 定期检查和清理日志文件
