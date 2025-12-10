# AutoPackageMainViewModel事件订阅修复说明

## 问题背景

在删除重复的`PackageProcessingService`后，`AutoPackageMainViewModel`中对该服务的引用失效，导致UI无法接收包裹处理和扫码完成的事件通知。

## 问题分析

### 原有实现

**PackageProcessingService**（已删除）：
```csharp
public class PackageProcessingService : OpStationServiceBase
{
    // 事件定义
    public event EventHandler<PackageInfo>? PackageProcessed;
    public event EventHandler<ScanResult>? ScanCompleted;
    
    // 在处理完成时触发事件
    PackageProcessed?.Invoke(this, packageInfo);
    ScanCompleted?.Invoke(this, scanResult);
}
```

**AutoPackageMainViewModel**（原有引用）：
```csharp
public class AutoPackageMainViewModel : ObservableObject
{
    private readonly PackageProcessingService _packageProcessing;  // ❌ 服务已删除
    
    private void SubscribeEvents()
    {
        _packageProcessing.PackageProcessed += OnPackageProcessed;  // ❌ 无法订阅
        _packageProcessing.ScanCompleted += OnScanCompleted;        // ❌ 无法订阅
    }
}
```

### 新实现

**AutoPlcMesPrintService**（保留的服务）：
- 功能更完整（包含重拍机制、去重机制）
- 但缺少事件定义和触发

## 解决方案

### 1. 在AutoPlcMesPrintService中添加事件

```csharp
public class AutoPlcMesPrintService : OpStationServiceBase
{
    // 事件：用于通知UI更新
    public event EventHandler<PackageInfo>? PackageProcessed;
    public event EventHandler<ScanResult>? ScanCompleted;
    
    // ... 其他代码 ...
}
```

### 2. 修改ProcessMesData方法返回PackageInfo

**修改前**：
```csharp
private async Task ProcessMesData(string rawData, CancellationToken ct)
{
    // ... 处理逻辑 ...
    // ❌ 没有返回值
}
```

**修改后**：
```csharp
private async Task<PackageInfo?> ProcessMesData(string rawData, CancellationToken ct)
{
    // ... 处理逻辑 ...
    return packageInfo;  // ✅ 返回PackageInfo
}
```

### 3. 在适当位置触发事件

#### 触发PackageProcessed事件

```csharp
private async Task ProcessMesPrintRequest(CancellationToken ct)
{
    // 解析并上传MES
    var packageInfo = await ProcessMesData(plcDataString, ct);

    // 触发包裹处理完成事件
    if (packageInfo != null)
    {
        PackageProcessed?.Invoke(this, packageInfo);  // ✅ 通知UI
    }
    
    // ... 继续处理 ...
}
```

#### 触发ScanCompleted事件

**首次拍照成功**：
```csharp
if (!scanResult.Contains("NG", StringComparison.OrdinalIgnoreCase))
{
    // 拍照成功
    await HandleCaptureSuccess(scanResult, plcDataString, ct);
    
    // 触发扫码成功事件
    ScanCompleted?.Invoke(this, new ScanResult
    {
        Success = true,
        Data = scanResult,
        Timestamp = DateTime.Now
    });  // ✅ 通知UI
}
```

**重拍成功**：
```csharp
if (!result.Contains("NG", StringComparison.OrdinalIgnoreCase))
{
    // 重拍成功
    await HandleCaptureSuccess(result, plcDataString, ct);
    
    // 触发扫码成功事件
    ScanCompleted?.Invoke(this, new ScanResult
    {
        Success = true,
        Data = result,
        Timestamp = DateTime.Now
    });  // ✅ 通知UI
    
    return true;
}
```

**重拍失败**：
```csharp
if (!retrySuccess)
{
    // 重拍失败
    await HandleCaptureFailure(plcDataString, ct);
    
    // 触发扫码失败事件
    ScanCompleted?.Invoke(this, new ScanResult
    {
        Success = false,
        ErrorMessage = "扫码失败（三次重拍均失败）",
        Timestamp = DateTime.Now
    });  // ✅ 通知UI
}
```

### 4. 更新AutoPackageMainViewModel的引用

**修改前**：
```csharp
public class AutoPackageMainViewModel : ObservableObject
{
    private readonly PackageProcessingService _packageProcessing;  // ❌ 已删除
    
    public AutoPackageMainViewModel(
        PackageProcessingService packageProcessing,  // ❌ 已删除
        ...)
    {
        _packageProcessing = packageProcessing;
    }
    
    private void SubscribeEvents()
    {
        _packageProcessing.PackageProcessed += OnPackageProcessed;  // ❌ 无法订阅
        _packageProcessing.ScanCompleted += OnScanCompleted;
    }
}
```

**修改后**：
```csharp
public class AutoPackageMainViewModel : ObservableObject
{
    private readonly AutoPlcMesPrintService _autoPlcMesPrint;  // ✅ 使用新服务
    
    public AutoPackageMainViewModel(
        AutoPlcMesPrintService autoPlcMesPrint,  // ✅ 注入新服务
        ...)
    {
        _autoPlcMesPrint = autoPlcMesPrint;
    }
    
    private void SubscribeEvents()
    {
        // 包裹处理事件（自动收包机PLC MES打印服务）
        _autoPlcMesPrint.PackageProcessed += OnPackageProcessed;  // ✅ 订阅成功
        _autoPlcMesPrint.ScanCompleted += OnScanCompleted;        // ✅ 订阅成功
    }
}
```

## 事件流程图

```
┌─────────────────────────────────────────────────────────┐
│         AutoPlcMesPrintService                          │
├─────────────────────────────────────────────────────────┤
│                                                         │
│  1. 读取PLC请求 (DB1001.528 = 1)                       │
│  2. 解析并上传MES                                       │
│  3. 触发 PackageProcessed 事件 ──────────┐            │
│  4. 执行德利捷拍照                        │            │
│  5. 触发 ScanCompleted 事件 ─────────────┼────┐       │
│                                           │    │       │
└───────────────────────────────────────────┼────┼───────┘
                                            │    │
                                            ↓    ↓
┌─────────────────────────────────────────────────────────┐
│         AutoPackageMainViewModel                        │
├─────────────────────────────────────────────────────────┤
│                                                         │
│  OnPackageProcessed(PackageInfo)                       │
│  ├─ 更新当前包裹信息                                    │
│  ├─ 增加处理计数                                        │
│  ├─ 添加MES记录                                         │
│  └─ 添加日志                                            │
│                                                         │
│  OnScanCompleted(ScanResult)                           │
│  ├─ 更新成功/失败计数                                   │
│  ├─ 添加扫码记录                                        │
│  └─ 添加日志                                            │
│                                                         │
└─────────────────────────────────────────────────────────┘
                    │
                    ↓
┌─────────────────────────────────────────────────────────┐
│         UI (ObservableCollection)                       │
├─────────────────────────────────────────────────────────┤
│                                                         │
│  - FlowRecords (分流记录)                               │
│  - MesRecords (MES记录)                                 │
│  - ScanRecords (扫码记录)                               │
│  - LogRecords (日志记录)                                │
│  - TodayProcessedCount (今日处理数)                     │
│  - TodaySuccessCount (今日成功数)                       │
│  - TodayFailCount (今日失败数)                          │
│                                                         │
└─────────────────────────────────────────────────────────┘
```

## UI更新内容

### 1. 包裹处理完成（PackageProcessed）

触发时机：MES上传完成后

UI更新：
- ✅ `TodayProcessedCount++` - 今日处理数+1
- ✅ `CurrentPackageBarcode` - 当前包裹条码
- ✅ `CurrentPackageBin` - 当前包裹Bin号
- ✅ `CurrentPackageQuantity` - 当前包裹数量
- ✅ `MesRecords.Insert(0, record)` - 添加MES记录
- ✅ `LogRecords.Insert(0, log)` - 添加日志

### 2. 扫码完成（ScanCompleted）

触发时机：
- 首次拍照成功
- 重拍成功（1-3次）
- 三次重拍均失败

UI更新：
- ✅ `TodaySuccessCount++` - 成功时计数+1
- ✅ `TodayFailCount++` - 失败时计数+1
- ✅ `ScanRecords.Insert(0, record)` - 添加扫码记录
- ✅ `LogRecords.Insert(0, log)` - 添加日志

## 线程安全

所有UI更新都使用`Dispatcher.UIThread.Post()`确保线程安全：

```csharp
private void OnPackageProcessed(object? sender, PackageInfo package)
{
    // 必须在UI线程上更新ObservableProperty
    Avalonia.Threading.Dispatcher.UIThread.Post(() =>
    {
        TodayProcessedCount++;
        CurrentPackageBarcode = package.Barcode;
        CurrentPackageBin = package.BinNumber.ToString();
        CurrentPackageQuantity = package.Quantity.ToString();
    });
    
    // ... 其他操作 ...
}
```

## 编译验证

```
✅ AutoPlcMesPrintService.cs - No diagnostics found
✅ AutoPackageMainViewModel.cs - No diagnostics found
```

## 测试建议

### 1. 事件触发测试

```csharp
// 模拟PLC发送MES打印请求
1. 设置 DB1001.528 = 1
2. 设置 DB1001.536 = "5,10,1234567890,A,1"
3. 验证 PackageProcessed 事件触发
4. 验证 UI 显示更新
```

### 2. 扫码成功测试

```csharp
// 模拟扫码器返回成功
1. 模拟扫码器返回有效条码
2. 验证 ScanCompleted 事件触发（Success=true）
3. 验证 TodaySuccessCount 增加
4. 验证扫码记录添加
```

### 3. 扫码失败测试

```csharp
// 模拟扫码器返回NG
1. 模拟扫码器返回"NG"
2. 验证重拍机制触发（最多3次）
3. 验证 ScanCompleted 事件触发（Success=false）
4. 验证 TodayFailCount 增加
```

## 总结

通过以下修改，成功恢复了UI事件订阅功能：

1. ✅ 在`AutoPlcMesPrintService`中添加了`PackageProcessed`和`ScanCompleted`事件
2. ✅ 修改`ProcessMesData`方法返回`PackageInfo`
3. ✅ 在适当位置触发事件（MES上传后、拍照成功/失败后）
4. ✅ 更新`AutoPackageMainViewModel`的服务引用
5. ✅ 保持线程安全的UI更新机制

现在UI可以正常接收并显示：
- 包裹处理信息
- MES上传记录
- 扫码成功/失败记录
- 实时统计数据

---

**修复时间**：2025-12-10  
**修复状态**：✅ 完成  
**编译状态**：✅ 通过  
**测试状态**：⏳ 待测试
