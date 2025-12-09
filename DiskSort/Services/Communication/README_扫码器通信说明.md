# 扫码器通信说明

## 概述

德利捷（Datalogic）扫码器通过TCP/IP进行通信，使用简单的文本命令协议。

## 架构设计

### 1. DatalogicScannerHelper
底层TCP通信助手类，负责：
- TCP连接管理
- 数据收发
- 异步操作
- 错误处理
- 连接状态监控

### 2. ScannerService
服务层封装，负责：
- 集成到框架服务管理
- 自动重连
- 日志记录
- 事件通知

## 通信协议

### 命令格式
```
start  - 开始扫码
stop   - 停止扫码
```

### 数据格式
扫码器返回ASCII文本，以 `\r\n` 结尾。

## 使用示例

### 基本使用
```csharp
// 获取服务
var scannerService = app.IOC.Get<ScannerService>();

// 单次扫码
var result = await scannerService.TriggerScanAsync();
if (result != "NG")
{
    Console.WriteLine($"扫码成功: {result}");
}

// 带重试的扫码
var result = await scannerService.ScanAsync(); // 使用配置的重试次数

// 自定义重试次数
var result = await scannerService.ScanWithRetryAsync(5);
```

### 监听连接状态
```csharp
scannerService.ConnectionStateChanged += (s, connected) =>
{
    if (connected)
    {
        Console.WriteLine("扫码器已连接");
    }
    else
    {
        Console.WriteLine("扫码器已断开");
    }
};
```

### 直接使用助手类
```csharp
using var scanner = new DatalogicScannerHelper("192.168.180.47", 102, logger);

// 连接
await scanner.OpenAsync();

// 扫码
var result = await scanner.TriggerAsync(timeoutMs: 5000);

// 带重试
var result = await scanner.TriggerWithRetryAsync(
    retryCount: 3,
    timeoutMs: 5000,
    retryDelayMs: 500);

// 关闭
await scanner.CloseAsync();
```

## 配置

在 `AutoPackageAppConfig` 中配置：

```csharp
public class ScannerConnectionConfig
{
    public string Name { get; set; } = "德利捷扫码器";
    public string IpAddress { get; set; } = "192.168.180.47";
    public int Port { get; set; } = 102;
    public int RetryCount { get; set; } = 3;      // 重试次数
    public int RetryDelay { get; set; } = 500;    // 重试延迟(ms)
    public int Timeout { get; set; } = 5000;      // 超时时间(ms)
}
```

或在 `SystemConfig.json` 中配置：

```json
{
  "Scanner": {
    "Name": "德利捷扫码器",
    "IpAddress": "192.168.180.47",
    "Port": 102,
    "RetryCount": 3,
    "RetryDelay": 500,
    "Timeout": 5000
  }
}
```

## 优化特性

### 1. 异步操作
所有操作都是异步的，不会阻塞线程：
```csharp
await scanner.TriggerAsync();  // 异步扫码
```

### 2. 连接管理
- 自动重连机制
- 连接状态监控
- 连接池管理（防止并发连接）

### 3. 错误处理
- 超时处理
- 异常捕获
- 详细日志记录

### 4. 并发控制
使用 `SemaphoreSlim` 防止并发扫码：
```csharp
private readonly SemaphoreSlim _scanLock = new(1, 1);
```

### 5. 取消支持
所有异步操作支持取消：
```csharp
var cts = new CancellationTokenSource();
var result = await scanner.TriggerAsync(ct: cts.Token);
```

## 工作流程

### 扫码流程
```
1. 检查连接状态
   ↓
2. 如未连接，尝试连接
   ↓
3. 清空上次数据
   ↓
4. 发送 "start" 命令
   ↓
5. 等待数据接收（最多timeout毫秒）
   ↓
6. 接收到数据 → 返回结果
   ↓
7. 超时 → 发送 "stop" 命令 → 返回 "NG"
```

### 重试流程
```
第1次尝试
   ↓ 失败
等待 RetryDelay 毫秒
   ↓
第2次尝试
   ↓ 失败
等待 RetryDelay 毫秒
   ↓
第3次尝试
   ↓ 失败
返回 "NG"
```

## 与原实现的对比

| 特性 | 原实现 (DecodeHelper) | 新实现 (DatalogicScannerHelper) |
|------|---------------------|--------------------------------|
| 异步支持 | ❌ 同步阻塞 | ✅ 完全异步 |
| 连接管理 | ⚠️ 简单 | ✅ 完善的连接池和状态管理 |
| 错误处理 | ⚠️ 基础 | ✅ 详细的异常处理和日志 |
| 取消支持 | ❌ 不支持 | ✅ 支持 CancellationToken |
| 并发控制 | ❌ 无 | ✅ 使用信号量防止并发 |
| 事件通知 | ⚠️ 简单 | ✅ 完整的事件系统 |
| 资源释放 | ⚠️ 手动 | ✅ 实现 IDisposable |
| 日志集成 | ❌ 外部依赖 | ✅ 集成框架日志 |
| 重试机制 | ❌ 外部实现 | ✅ 内置重试逻辑 |

## 故障排查

### 1. 连接失败
```
问题：无法连接到扫码器
检查：
- IP地址和端口是否正确
- 网络是否通畅（ping 192.168.180.47）
- 扫码器是否开机
- 防火墙是否阻止
```

### 2. 扫码超时
```
问题：扫码总是返回 "NG"
检查：
- 扫码器是否正常工作
- 条码是否清晰
- 超时时间是否足够（默认5秒）
- 查看日志中的详细错误信息
```

### 3. 连接断开
```
问题：连接频繁断开
检查：
- 网络稳定性
- 扫码器设备状态
- 查看日志中的断开原因
```

## 性能优化

### 1. 连接复用
保持连接打开，避免频繁连接/断开：
```csharp
// ✅ 好的做法
await scanner.OpenAsync();
for (int i = 0; i < 100; i++)
{
    var result = await scanner.TriggerAsync();
}
await scanner.CloseAsync();

// ❌ 不好的做法
for (int i = 0; i < 100; i++)
{
    await scanner.OpenAsync();
    var result = await scanner.TriggerAsync();
    await scanner.CloseAsync();
}
```

### 2. 合理设置超时
根据实际情况调整超时时间：
```csharp
// 快速扫码（条码清晰）
var result = await scanner.TriggerAsync(timeoutMs: 2000);

// 慢速扫码（条码模糊或距离远）
var result = await scanner.TriggerAsync(timeoutMs: 10000);
```

### 3. 减少重试次数
如果扫码环境良好，可以减少重试次数：
```csharp
var result = await scanner.TriggerWithRetryAsync(retryCount: 1);
```

## 测试建议

### 单元测试
```csharp
[Fact]
public async Task TriggerAsync_ShouldReturnData_WhenScanSuccessful()
{
    // Arrange
    var scanner = new DatalogicScannerHelper("192.168.180.47", 102);
    await scanner.OpenAsync();
    
    // Act
    var result = await scanner.TriggerAsync();
    
    // Assert
    Assert.NotEqual("NG", result);
    
    // Cleanup
    await scanner.CloseAsync();
}
```

### 集成测试
```csharp
[Fact]
public async Task ScannerService_ShouldAutoReconnect_WhenConnectionLost()
{
    // 测试自动重连机制
}
```

## 注意事项

1. **线程安全**: 所有方法都是线程安全的
2. **资源释放**: 使用完毕后调用 `Dispose()` 或 `CloseAsync()`
3. **异常处理**: 所有异常都会被捕获并记录日志
4. **超时设置**: 根据实际环境调整超时时间
5. **重试策略**: 根据业务需求调整重试次数和延迟
