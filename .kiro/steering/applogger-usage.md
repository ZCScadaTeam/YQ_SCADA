---
inclusion: always
---

# AppLogger 使用规范

## 强制规则

**永远不要使用 `Microsoft.Extensions.Logging.ILogger`**

本项目使用自定义的 `AppLogger` (来自 `INET.Tools`)，不使用 Microsoft.Extensions.Logging。

## 正确的Logger使用方式

### 1. 引入命名空间

```csharp
using INET.Tools;
using ZC.IOC;
```

### 2. 依赖注入方式（推荐）

```csharp
public class MyService
{
    private readonly AppLogger _logger;

    public MyService([Inject(Name = "MyService")] AppLogger logger)
    {
        _logger = logger;
    }
}
```

### 3. 日志方法

- `_logger.Info("消息")` - 信息日志
- `_logger.Warn("消息")` - 警告日志
- `_logger.Error("消息")` - 错误日志
- `_logger.Error(ex, "消息")` - 带异常的错误日志
- `_logger.Debug("消息")` - 调试日志

### 4. 错误示例（禁止使用）

```csharp
// ❌ 错误 - 不要使用
using Microsoft.Extensions.Logging;
private readonly ILogger<MyClass> _logger;
_logger.LogInformation("消息");
_logger.LogWarning("消息");
_logger.LogError("消息");
```

### 5. 正确示例

```csharp
// ✅ 正确
using INET.Tools;
using ZC.IOC;

public class PlcConnectionPool
{
    private readonly AppLogger _logger;

    public PlcConnectionPool([Inject(Name = "PlcConnectionPool")] AppLogger logger)
    {
        _logger = logger;
    }

    public void DoSomething()
    {
        _logger.Info("操作开始");
        _logger.Warn("警告信息");
        _logger.Error(ex, "错误信息");
    }
}
```

## Logger命名规范

Logger名称应该使用类名或服务名：
- `[Inject(Name = "PlcConnectionPool")]` - 类名
- `[Inject(Name = "AlarmCollector")]` - 服务简称
- `[Inject(Name = "MesUpload")]` - 服务简称

## 记住

1. 永远使用 `AppLogger`，不使用 `ILogger<T>`
2. 永远使用 `Info/Warn/Error/Debug`，不使用 `LogInformation/LogWarning/LogError`
3. 永远通过 `[Inject(Name = "...")]` 注入，不使用构造函数参数类型注入
