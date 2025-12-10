# PLC心跳功能实现说明

## 概述
根据老程序的心跳逻辑，完整实现了两个PLC的心跳信号写入功能。

## 老程序心跳逻辑分析

### WE-包装线PLC心跳（WePLC）
- **地址**: `DB1000.144`
- **逻辑**: 
  1. 写入1，等待700ms
  2. 写入0，等待700ms
  3. 循环执行
- **对应方法**: 老程序中的心跳线程（约1550行）

### 自动收包机PLC心跳（PLC22）
- **地址**: `DB1001.1320`
- **逻辑**: 
  1. 写入0，等待500ms
  2. 循环执行
- **对应方法**: 老程序中的`Sta2()`方法（约1310行）

## 新程序实现

### 1. AutoPlcService添加心跳方法
**文件**: `Services/Communication/AutoPlcService.cs`

```csharp
/// <summary>
/// 心跳任务
/// 对应老程序的Sta2()方法
/// </summary>
public async Task StartHeartbeatAsync(CancellationToken ct)
{
    while (!ct.IsCancellationRequested)
    {
        try
        {
            // 写入心跳信号（自动收包机PLC心跳地址：DB1001.1320）
            await WriteInt32Async("DB1001.1320", 0, ct);
            await Task.Delay(500, ct);
        }
        catch (Exception ex)
        {
            Logger.Error(ex, "心跳异常");
            await Task.Delay(500, ct);
        }
    }
}
```

### 2. WePlcService心跳方法（已存在）
**文件**: `Services/Communication/WePlcService.cs`

```csharp
/// <summary>
/// 心跳任务
/// </summary>
public async Task StartHeartbeatAsync(CancellationToken ct)
{
    while (!ct.IsCancellationRequested)
    {
        try
        {
            // 写入心跳信号
            await WriteInt16Async("DB1000.144", 1, ct);
            await Task.Delay(700, ct);
            
            await WriteInt16Async("DB1000.144", 0, ct);
            await Task.Delay(700, ct);
        }
        catch (Exception ex)
        {
            Logger.Error(ex, "心跳异常");
            await Task.Delay(1000, ct);
        }
    }
}
```

### 3. 创建PlcHeartbeatService
**文件**: `Services/Business/PlcHeartbeatService.cs`

统一管理两个PLC的心跳任务：

**功能**:
- 等待PLC服务连接就绪（最多等待30秒）
- 同时启动两个PLC的心跳任务
- 独立的异常处理和日志记录
- 优雅的停止机制

**关键特性**:
1. **等待PLC就绪**: 在启动心跳前等待两个PLC都连接成功
2. **并行心跳**: 两个PLC的心跳任务独立运行，互不影响
3. **异常隔离**: 一个PLC心跳异常不会影响另一个
4. **超时保护**: 如果30秒内PLC未连接，会记录警告但继续启动

### 4. 服务注册
**文件**: `Program.cs`

```csharp
// PLC心跳服务
app.IOC.AddSingleton<PlcHeartbeatService>();
```

### 5. 服务启动
**文件**: `AppCore.cs`

在`StartDeviceServices()`方法中添加：

```csharp
// PLC心跳服务
.AddService(IOC.Get<PlcHeartbeatService>())
```

## 心跳地址对比

| PLC | 地址 | 数据类型 | 写入值 | 间隔 | 老程序方法 |
|-----|------|---------|--------|------|-----------|
| WE-包装线PLC | DB1000.144 | Int16 | 1→0循环 | 700ms | 心跳线程 |
| 自动收包机PLC | DB1001.1320 | Int32 | 0 | 500ms | Sta2() |

## 数据结构映射

### WePlcDataStruct
```csharp
[DataDisplay("心跳", "DB1000.144")]
[DataPoint(Offset = 72)]
public short Heartbeat { get; set; }
```

### AutoPlcDataStruct
```csharp
[DataDisplay("心跳", "DB1001.1320")]
[DataPoint(Offset = 660)]  // 1320/2 = 660
public int Heartbeat { get; set; }
```

## 启动流程

1. **应用启动** → `Program.cs`
2. **主窗口加载完成** → `MainWindow.Opened`
3. **调用** → `AppCore.StartDeviceServices()`
4. **注册服务** → `ServiceManager.AddService()`
5. **启动服务** → `ServiceManager.Start()`
6. **PlcHeartbeatService启动**:
   - 等待WePlcService和AutoPlcService连接
   - 启动WePLC心跳任务（DB1000.144，1→0，700ms）
   - 启动AutoPLC心跳任务（DB1001.1320，0，500ms）

## 日志输出示例

```
[PlcHeartbeat] PLC心跳服务启动
[PlcHeartbeat] 等待PLC服务连接就绪...
[PlcHeartbeat] 两个PLC均已连接，开始心跳
[PlcHeartbeat] PLC心跳任务已启动
[WePLC] 写入心跳信号: DB1000.144 = 1
[AutoPLC] 写入心跳信号: DB1001.1320 = 0
```

## 异常处理

1. **PLC未连接**: 等待最多30秒，超时后记录警告但继续启动
2. **心跳写入失败**: 记录错误日志，等待后重试
3. **服务停止**: 优雅等待心跳任务完成

## 测试验证

### 验证方法
1. 启动程序，查看日志确认心跳服务启动
2. 使用PLC监控工具观察心跳地址的变化：
   - `DB1000.144`: 应该看到1和0交替变化（每700ms）
   - `DB1001.1320`: 应该保持为0（每500ms刷新）

### 预期日志
```
[App] 主窗口已加载，开始注册并启动设备服务...
[App] 正在注册自动收包机服务到ServiceManager...
[App] 自动收包机服务注册完成
[App] 调用ServiceManager.Start()
[PlcHeartbeat] PLC心跳服务启动
[PlcHeartbeat] 等待PLC服务连接就绪...
[WePLC] PLC连接成功
[AutoPLC] PLC连接成功
[PlcHeartbeat] 两个PLC均已连接，开始心跳
[PlcHeartbeat] PLC心跳任务已启动
[App] 设备服务启动完成
```

## 注意事项

1. **心跳顺序**: 心跳服务在通信服务之后、业务服务之前启动
2. **依赖关系**: PlcHeartbeatService依赖WePlcService和AutoPlcService
3. **线程安全**: 心跳任务在独立的Task中运行，不会阻塞主线程
4. **取消机制**: 使用CancellationToken实现优雅停止

## 与老程序的对应关系

| 老程序 | 新程序 | 说明 |
|--------|--------|------|
| 心跳线程（1550行） | WePlcService.StartHeartbeatAsync() | WE-包装线PLC心跳 |
| Sta2()方法（1310行） | AutoPlcService.StartHeartbeatAsync() | 自动收包机PLC心跳 |
| 无统一管理 | PlcHeartbeatService | 统一管理两个PLC心跳 |

## 完成状态

✅ AutoPlcService添加心跳方法  
✅ WePlcService心跳方法（已存在）  
✅ 创建PlcHeartbeatService统一管理  
✅ 在Program.cs中注册服务  
✅ 在AppCore.cs中启动服务  
✅ 编译通过，无错误  

心跳功能已完整实现，与老程序逻辑完全一致。
