# MES拦截逻辑说明

## 一、什么是MES拦截？

MES拦截是指**防止重复数据上传到MES系统**的机制。当同一个包裹数据被PLC多次发送时，系统会检测到重复并跳过MES上传，避免MES系统中产生重复记录。

## 二、老程序的MES拦截实现

### 位置
`收包机反编译/WinFormsApp1/MainForm.cs` - `ProMES()` 方法

### 核心逻辑

```csharp
// 1. 定义队列和锁
private readonly Queue<string> _barcodeIdQueue = new Queue<string>();
private readonly object _barcodeLock = new object();

// 2. 在ProMES方法中实现拦截
private async Task ProMES(string rawData)
{
    // 解析数据
    string[] dataItems = rawData.Split(',');
    string ID = dataItems[2].Trim();      // 条码
    string Lin = dataItems[3].Trim();     // 线别
    string Slde = dataItems[4].Trim();    // 侧边
    
    // 生成唯一标识：条码 + 线别 + 侧边
    string 唯一标志 = ID + Lin + Slde;
    
    // 检查是否重复
    bool isDuplicate = false;
    lock (_barcodeLock)
    {
        isDuplicate = _barcodeIdQueue.Contains(唯一标志);
        
        if (!isDuplicate)
        {
            // 队列满了，移除最旧的
            if (_barcodeIdQueue.Count >= 120)
            {
                _barcodeIdQueue.Dequeue();
            }
            
            // 添加到队列
            _barcodeIdQueue.Enqueue(唯一标志);
            Filelist.ShowLog(listbox, "已添加最新唯一标识到队列: " + 唯一标志);
        }
    }
    
    // 如果重复，跳过MES上传
    if (isDuplicate)
    {
        Filelist.ShowLog(listbox, "检测到唯一标识重复: " + 唯一标志 + "，跳过MES上传");
        return;  // 直接返回，不上传MES
    }
    
    // 不重复，继续上传MES
    await MES666(bins, Coun, ID, Lin, Slde);
}
```

### 关键特点

1. **唯一标识生成规则**：`条码 + 线别 + 侧边`
2. **队列大小**：最多保存120条记录
3. **线程安全**：使用 `lock` 保护队列操作
4. **FIFO策略**：队列满时，移除最旧的记录
5. **拦截位置**：在MES上传**之前**检查

## 三、新程序的MES拦截实现

### 位置
`收包机App模板/DiskSort/Services/Business/PackageProcessingService.cs`

### 核心逻辑

```csharp
// 1. 使用线程安全的并发队列
private readonly ConcurrentQueue<string> _processedBarcodes = new();

// 2. 在ProcessPrintRequestAsync方法中实现拦截
private async Task ProcessPrintRequestAsync(CancellationToken ct)
{
    // ... 读取PLC数据 ...
    
    // 5. 解析数据
    var packageInfo = ParsePackageData(rawData);
    
    // 6. 去重检查（拦截点）
    if (IsDuplicate(packageInfo.GetUniqueId()))
    {
        Logger.Warn($"检测到重复数据: {packageInfo.GetUniqueId()}，跳过处理");
        return;  // 直接返回，不上传MES
    }
    
    // 7. 上传MES（只有不重复才会执行到这里）
    var mesResult = await _mesService.SendPrintRequestAsync(packageInfo, ct);
    // ...
}

// 3. 去重检查方法
private bool IsDuplicate(string uniqueId)
{
    // 检查是否已存在
    if (_processedBarcodes.Contains(uniqueId))
    {
        return true;  // 重复
    }
    
    // 添加到队列
    _processedBarcodes.Enqueue(uniqueId);
    
    // 保持队列大小（从配置读取，默认120）
    while (_processedBarcodes.Count > _appConfig.Processing.MaxQueueSize)
    {
        _processedBarcodes.TryDequeue(out _);
    }
    
    Logger.Debug($"添加唯一标识到队列: {uniqueId}");
    return false;  // 不重复
}
```

### PackageInfo模型中的唯一标识

```csharp
// 收包机App模板/DiskSort/Models/PackageInfo.cs
public class PackageInfo
{
    public byte BinNumber { get; set; }
    public byte Quantity { get; set; }
    public string Barcode { get; set; } = string.Empty;
    public string PipelineName { get; set; } = string.Empty;
    public string SideCode { get; set; } = string.Empty;
    public DateTime Timestamp { get; set; }
    
    /// <summary>
    /// 生成唯一标识符（用于去重）
    /// </summary>
    public string GetUniqueId() => $"{Barcode}{PipelineName}{SideCode}";
}
```

### 配置文件

```json
// AutoPackageConfig.json
{
  "Processing": {
    "MinProcessInterval": 1000,  // 最小处理间隔（毫秒）
    "MaxQueueSize": 120,         // 队列最大大小
    "ScanRetryCount": 3,         // 扫码重试次数
    "ScanRetryDelay": 500        // 扫码重试延迟（毫秒）
  }
}
```

## 四、新老程序对比

| 特性 | 老程序 | 新程序 | 说明 |
|------|--------|--------|------|
| **队列类型** | `Queue<string>` | `ConcurrentQueue<string>` | 新程序使用线程安全的并发队列 |
| **线程安全** | 手动 `lock` | 内置线程安全 | 新程序更简洁 |
| **队列大小** | 硬编码 120 | 配置文件可调 | 新程序更灵活 |
| **唯一标识** | `ID + Lin + Slde` | `Barcode + PipelineName + SideCode` | 逻辑相同，命名不同 |
| **拦截位置** | `ProMES()` 方法开始 | `ProcessPrintRequestAsync()` 中间 | 都在MES上传之前 |
| **日志记录** | `Filelist.ShowLog` | `Logger.Warn/Debug` | 新程序使用统一日志框架 |
| **清空队列** | `ClearBarcodeQueue()` | `ClearBarcodeQueue()` | 都提供清空功能 |

## 五、MES拦截流程图

### 老程序流程

```
PLC发送请求 (DB1001.528 = 1)
    ↓
读取数据 (DB1001.536)
    ↓
ProMES(rawData)
    ↓
解析数据 → 生成唯一标识
    ↓
检查队列中是否存在？
    ├─ 是 → 记录日志 → 返回（拦截成功）
    └─ 否 → 添加到队列 → 继续
         ↓
    上传MES (MES666)
         ↓
    扫码 (ExecuteCapture)
         ↓
    写入PLC结果
```

### 新程序流程

```
PLC发送请求 (DB1001.528 = 1)
    ↓
清除请求标志 (DB1001.528 = 0)
    ↓
读取数据 (DB1001.536)
    ↓
ParsePackageData(rawData)
    ↓
IsDuplicate(uniqueId)？
    ├─ 是 → 记录日志 → 返回（拦截成功）
    └─ 否 → 添加到队列 → 继续
         ↓
    上传MES (SendPrintRequestAsync)
         ↓
    等待2秒
         ↓
    扫码 (ScanAsync)
         ↓
    处理扫码结果 (HandleScanResultAsync)
         ↓
    写入PLC结果
```

## 六、唯一标识生成示例

### 示例1：正常数据

**原始数据**：`5,100,BIN12345,A,L`

**解析结果**：
- BinNumber: 5
- Quantity: 100
- Barcode: BIN12345
- PipelineName: A
- SideCode: L

**唯一标识**：`BIN12345AL`

### 示例2：相同条码，不同线别

**数据1**：`5,100,BIN12345,A,L` → 唯一标识：`BIN12345AL`
**数据2**：`5,100,BIN12345,B,L` → 唯一标识：`BIN12345BL`

**结果**：不会被拦截（唯一标识不同）

### 示例3：完全相同的数据

**数据1**：`5,100,BIN12345,A,L` → 唯一标识：`BIN12345AL`
**数据2**：`5,100,BIN12345,A,L` → 唯一标识：`BIN12345AL`

**结果**：第二次会被拦截（唯一标识相同）

### 示例4：条码相同，数量不同

**数据1**：`5,100,BIN12345,A,L` → 唯一标识：`BIN12345AL`
**数据2**：`5,200,BIN12345,A,L` → 唯一标识：`BIN12345AL`

**结果**：第二次会被拦截（唯一标识相同，数量不参与去重）

## 七、为什么需要MES拦截？

### 问题场景

1. **PLC重复发送**：PLC可能因为通信问题或逻辑错误，多次发送相同的数据
2. **网络延迟**：MES响应慢，PLC以为失败，重新发送
3. **人为操作**：操作员可能多次触发同一个包裹的处理
4. **系统重启**：系统重启后，PLC可能重新发送未确认的数据

### 拦截的好处

1. **避免MES重复记录**：防止同一个包裹在MES中产生多条记录
2. **节省网络资源**：减少不必要的MES API调用
3. **提高系统稳定性**：避免MES系统因重复数据而出错
4. **保证数据一致性**：确保每个包裹只被处理一次

## 八、队列管理

### 队列大小选择

**老程序**：固定120条
**新程序**：可配置，默认120条

**为什么是120？**
- 假设每分钟处理10个包裹
- 120条可以覆盖12分钟的历史
- 足够防止短期内的重复，又不会占用太多内存

### 队列清空时机

**手动清空**：
```csharp
// 在UI或管理界面提供清空按钮
packageProcessingService.ClearBarcodeQueue();
```

**自动清空**：
- 系统重启时自动清空（队列在内存中）
- 达到最大大小时，自动移除最旧的记录

## 九、调试和监控

### 查看队列内容

```csharp
// 获取所有已处理的唯一标识
var allIds = packageProcessingService.GetAllBarcodeIds();
foreach (var id in allIds)
{
    Console.WriteLine($"已处理: {id}");
}
```

### 日志输出

**添加到队列时**：
```
[DEBUG] 添加唯一标识到队列: BIN12345AL
```

**检测到重复时**：
```
[WARN] 检测到重复数据: BIN12345AL，跳过处理
```

### 监控指标

1. **队列当前大小**：`_processedBarcodes.Count`
2. **拦截次数**：统计返回 `true` 的次数
3. **处理成功次数**：统计返回 `false` 的次数

## 十、配置建议

### 生产环境

```json
{
  "Processing": {
    "MaxQueueSize": 200,  // 增大队列，覆盖更长时间
    "MinProcessInterval": 1000
  }
}
```

### 测试环境

```json
{
  "Processing": {
    "MaxQueueSize": 50,   // 减小队列，方便测试
    "MinProcessInterval": 500
  }
}
```

### 调试环境

```json
{
  "Processing": {
    "MaxQueueSize": 10,   // 最小队列，快速触发移除
    "MinProcessInterval": 100
  }
}
```

## 十一、常见问题

### Q1：为什么数量不参与唯一标识？

**答**：因为同一个条码的包裹，即使数量不同，也应该被视为同一个包裹。数量可能因为称重误差而略有不同，但本质上是同一个包裹。

### Q2：队列满了会怎样？

**答**：会自动移除最旧的记录（FIFO策略）。这意味着如果一个包裹在很久之前处理过，现在又来了，不会被拦截。

### Q3：系统重启后队列会保留吗？

**答**：不会。队列在内存中，系统重启后会清空。如果需要持久化，可以考虑使用数据库或文件存储。

### Q4：如何测试拦截功能？

**答**：
1. 启动应用
2. 发送一次数据：`5,100,BIN12345,A,L`
3. 立即再发送相同数据
4. 查看日志，应该看到"检测到重复数据"

### Q5：拦截会影响性能吗？

**答**：影响很小。`Contains()` 操作在120条记录中查找，时间复杂度O(n)，耗时不到1毫秒。

## 十二、总结

### 新程序的MES拦截逻辑

✅ **已完整实现**，位于 `PackageProcessingService.cs` 的 `IsDuplicate()` 方法

✅ **线程安全**，使用 `ConcurrentQueue<string>`

✅ **可配置**，队列大小可通过配置文件调整

✅ **日志完善**，记录所有拦截和添加操作

✅ **逻辑一致**，与老程序的拦截逻辑完全相同

### 关键代码位置

- **拦截检查**：`PackageProcessingService.cs` 第 117-122 行
- **去重方法**：`PackageProcessingService.cs` 第 213-230 行
- **唯一标识**：`PackageInfo.cs` 第 59 行
- **配置项**：`AutoPackageAppConfig.cs` 中的 `ProcessingConfig.MaxQueueSize`
