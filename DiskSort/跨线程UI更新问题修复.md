# 跨线程UI更新问题修复

## 问题描述

在`AutoPackageMainViewModel`中，事件处理方法直接更新了`ObservableProperty`属性，但这些事件是从后台线程（服务线程）触发的，导致跨线程访问UI异常。

---

## 问题原因

### 触发流程

```
1. 服务在后台线程运行（如PLC服务的Main循环）
2. 服务触发事件（如PackageProcessed事件）
3. ViewModel的事件处理方法在后台线程执行
4. 直接更新ObservableProperty属性
5. 属性变更通知触发UI更新
6. ❌ 跨线程访问UI异常
```

### 问题代码示例

```csharp
// ❌ 错误：在后台线程直接更新UI属性
private void OnPackageProcessed(object? sender, PackageInfo package)
{
    // 这些属性更新会触发UI通知，但当前在后台线程
    TodayProcessedCount++;  // ❌ 跨线程
    CurrentPackageBarcode = package.Barcode;  // ❌ 跨线程
    CurrentPackageBin = package.BinNumber.ToString();  // ❌ 跨线程
    CurrentPackageQuantity = package.Quantity.ToString();  // ❌ 跨线程
}
```

---

## 解决方案

### 核心原则

**所有UI属性的更新必须在UI线程上执行**

使用`Dispatcher.UIThread.Post()`将属性更新调度到UI线程：

```csharp
// ✅ 正确：在UI线程上更新属性
private void OnPackageProcessed(object? sender, PackageInfo package)
{
    Avalonia.Threading.Dispatcher.UIThread.Post(() =>
    {
        TodayProcessedCount++;
        CurrentPackageBarcode = package.Barcode;
        CurrentPackageBin = package.BinNumber.ToString();
        CurrentPackageQuantity = package.Quantity.ToString();
    });
    
    // 非UI操作可以在当前线程执行
    AddLog($"包裹处理: {package.Barcode}", LogLevel.Info);
}
```

---

## 修复的方法

### 1. OnPackageProcessed

**修复前**：
```csharp
private void OnPackageProcessed(object? sender, PackageInfo package)
{
    TodayProcessedCount++;  // ❌ 跨线程
    CurrentPackageBarcode = package.Barcode;  // ❌ 跨线程
    CurrentPackageBin = package.BinNumber.ToString();  // ❌ 跨线程
    CurrentPackageQuantity = package.Quantity.ToString();  // ❌ 跨线程
    
    AddLog($"包裹处理: {package.Barcode}, Bin: {package.BinNumber}", LogLevel.Info);
    AddMesRecord(new MesRecord { ... });
}
```

**修复后**：
```csharp
private void OnPackageProcessed(object? sender, PackageInfo package)
{
    // ✅ 在UI线程上更新属性
    Avalonia.Threading.Dispatcher.UIThread.Post(() =>
    {
        TodayProcessedCount++;
        CurrentPackageBarcode = package.Barcode;
        CurrentPackageBin = package.BinNumber.ToString();
        CurrentPackageQuantity = package.Quantity.ToString();
    });
    
    AddLog($"包裹处理: {package.Barcode}, Bin: {package.BinNumber}", LogLevel.Info);
    AddMesRecord(new MesRecord { ... });
}
```

---

### 2. OnScanCompleted

**修复前**：
```csharp
private void OnScanCompleted(object? sender, ScanResult result)
{
    if (result.Success)
    {
        TodaySuccessCount++;  // ❌ 跨线程
        AddLog($"扫码成功: {result.Data}", LogLevel.Success);
    }
    else
    {
        TodayFailCount++;  // ❌ 跨线程
        AddLog($"扫码失败: {result.ErrorMessage}", LogLevel.Error);
    }
    
    AddScanRecord(new ScanRecord { ... });
}
```

**修复后**：
```csharp
private void OnScanCompleted(object? sender, ScanResult result)
{
    // ✅ 在UI线程上更新属性
    Avalonia.Threading.Dispatcher.UIThread.Post(() =>
    {
        if (result.Success)
        {
            TodaySuccessCount++;
        }
        else
        {
            TodayFailCount++;
        }
    });
    
    if (result.Success)
    {
        AddLog($"扫码成功: {result.Data}", LogLevel.Success);
    }
    else
    {
        AddLog($"扫码失败: {result.ErrorMessage}", LogLevel.Error);
    }
    
    AddScanRecord(new ScanRecord { ... });
}
```

---

### 3. PropertyChanged 事件处理

**修复前**：
```csharp
_autoPlcService.PropertyChanged += (s, e) =>
{
    if (e.PropertyName == nameof(_autoPlcService.IsConnected))
    {
        AutoPlcStatus = _autoPlcService.IsConnected ? "已连接" : "未连接";  // ❌ 跨线程
    }
};
```

**修复后**：
```csharp
_autoPlcService.PropertyChanged += (s, e) =>
{
    if (e.PropertyName == nameof(_autoPlcService.IsConnected))
    {
        // ✅ 在UI线程上更新属性
        Avalonia.Threading.Dispatcher.UIThread.Post(() =>
        {
            AutoPlcStatus = _autoPlcService.IsConnected ? "已连接" : "未连接";
        });
    }
};
```

---

## 判断规则

### 需要在UI线程更新的

✅ **ObservableProperty 属性**
```csharp
[ObservableProperty]
private string _statusText;  // 需要UI线程

[ObservableProperty]
private int _todayCount;  // 需要UI线程
```

✅ **ObservableCollection 操作**
```csharp
FlowRecords.Insert(0, record);  // 需要UI线程
MesRecords.Clear();  // 需要UI线程
```

### 不需要UI线程的

❌ **纯数据操作**
```csharp
var data = package.Barcode;  // 不需要
var count = records.Count;  // 不需要
```

❌ **日志记录**（如果AddLog内部已经处理了线程调度）
```csharp
AddLog("消息", LogLevel.Info);  // 内部已处理
```

---

## 完整的修复模式

### 模式1: 简单属性更新

```csharp
private void OnEvent(object? sender, EventArgs e)
{
    // 将所有UI属性更新包装在Post中
    Avalonia.Threading.Dispatcher.UIThread.Post(() =>
    {
        Property1 = value1;
        Property2 = value2;
        Property3 = value3;
    });
    
    // 非UI操作可以在外面
    DoSomeWork();
}
```

### 模式2: 条件更新

```csharp
private void OnEvent(object? sender, EventArgs e)
{
    // 先在当前线程做判断
    if (condition)
    {
        // 只在UI线程更新属性
        Avalonia.Threading.Dispatcher.UIThread.Post(() =>
        {
            Property1 = value1;
        });
        
        DoWorkA();
    }
    else
    {
        Avalonia.Threading.Dispatcher.UIThread.Post(() =>
        {
            Property2 = value2;
        });
        
        DoWorkB();
    }
}
```

### 模式3: 集合操作

```csharp
private void AddRecord(Record record)
{
    // 集合操作必须在UI线程
    Avalonia.Threading.Dispatcher.UIThread.Post(() =>
    {
        Records.Insert(0, record);
        
        while (Records.Count > 100)
        {
            Records.RemoveAt(Records.Count - 1);
        }
    });
}
```

---

## 为什么AddLog等方法不需要额外包装？

查看`AddLog`方法的实现：

```csharp
private void AddLog(string message, LogLevel level)
{
    // 内部已经使用了Dispatcher.UIThread.Post
    Avalonia.Threading.Dispatcher.UIThread.Post(() =>
    {
        LogRecords.Insert(0, new LogRecord
        {
            Timestamp = DateTime.Now,
            Level = level,
            Message = message
        });
        
        while (LogRecords.Count > 200)
        {
            LogRecords.RemoveAt(LogRecords.Count - 1);
        }
    });
}
```

因为`AddLog`、`AddFlowRecord`、`AddMesRecord`、`AddScanRecord`等方法**内部已经处理了线程调度**，所以调用它们时不需要额外包装。

---

## 检查清单

在ViewModel中检查以下内容：

### ✅ 已修复
- [x] `OnPackageProcessed` - 属性更新已包装
- [x] `OnScanCompleted` - 属性更新已包装
- [x] `_autoPlcService.PropertyChanged` - 属性更新已包装
- [x] `_wePlcService.PropertyChanged` - 属性更新已包装

### ✅ 已正确实现
- [x] `AddLog` - 内部已处理线程调度
- [x] `AddFlowRecord` - 内部已处理线程调度
- [x] `AddMesRecord` - 内部已处理线程调度
- [x] `AddScanRecord` - 内部已处理线程调度

### ⚠️ 需要注意
- [ ] `OnFlowCompleted` - 只调用AddLog和AddFlowRecord，无需修改
- [ ] `OnStation3Completed` - 只调用AddLog和AddFlowRecord，无需修改
- [ ] 命令方法（RelayCommand）- 通常在UI线程调用，无需修改

---

## 其他ViewModel的检查

### FlowLineViewModel

查看是否有类似问题：

```csharp
private void OnFlowCompleted(object? sender, FlowCompletedEventArgs e)
{
    // ✅ 需要在UI线程更新
    Avalonia.Threading.Dispatcher.UIThread.Post(() =>
    {
        TodayFlowCount++;
        
        if (e.Station == WorkStationType.Station1)
            Station1Count++;
        else if (e.Station == WorkStationType.Station2)
            Station2Count++;
    });
    
    AddLog($"{e.Station}分流: {e.Direction}", LogLevel.Info);
    AddFlowRecord(new FlowRecord { ... });
}
```

### PackageMachineViewModel

```csharp
private void OnPackageProcessed(object? sender, PackageInfo package)
{
    // ✅ 需要在UI线程更新
    Avalonia.Threading.Dispatcher.UIThread.Post(() =>
    {
        TodayProcessedCount++;
        CurrentPackageBarcode = package.Barcode;
        CurrentPackageBin = package.BinNumber.ToString();
        CurrentPackageQuantity = package.Quantity.ToString();
    });
    
    AddLog($"包裹处理: {package.Barcode}", LogLevel.Info);
    AddMesRecord(new MesRecord { ... });
}
```

### ScannerViewModel

```csharp
private void OnScanCompleted(object? sender, ScanResult result)
{
    // ✅ 需要在UI线程更新
    Avalonia.Threading.Dispatcher.UIThread.Post(() =>
    {
        TodayScanCount++;
        LastScanTime = DateTime.Now.ToString("HH:mm:ss");
        
        if (result.Success)
        {
            TodaySuccessCount++;
            LastScanData = result.Data ?? "-";
        }
        else
        {
            TodayFailCount++;
            LastScanData = "扫码失败";
        }
    });
    
    AddLog($"扫码: {result.Data}", LogLevel.Info);
    AddScanRecord(new ScanRecord { ... });
}
```

---

## 性能考虑

### Post vs InvokeAsync

```csharp
// Post - 异步，不等待，性能更好
Dispatcher.UIThread.Post(() => { Property = value; });

// InvokeAsync - 异步，可以等待结果
await Dispatcher.UIThread.InvokeAsync(() => { Property = value; });

// Invoke - 同步，会阻塞当前线程
Dispatcher.UIThread.Invoke(() => { Property = value; });  // 不推荐
```

**推荐使用`Post`**：
- 不阻塞当前线程
- 性能最好
- 适合大多数UI更新场景

---

## 总结

### 核心规则

1. **所有ObservableProperty属性的更新必须在UI线程**
2. **所有ObservableCollection的操作必须在UI线程**
3. **使用`Dispatcher.UIThread.Post()`包装UI更新**
4. **如果方法内部已处理线程调度，调用时无需包装**

### 修复步骤

1. 找到所有事件处理方法
2. 识别哪些操作更新了UI属性
3. 用`Dispatcher.UIThread.Post()`包装这些操作
4. 测试验证

### 验证方法

运行程序后：
- ✅ 不应该出现`PlatformNotSupportedException`
- ✅ UI应该正常更新
- ✅ 属性变更应该正确触发
- ✅ 数据绑定应该正常工作

---

**修复完成时间**: 2025-12-09  
**修复状态**: ✅ 完成  
**测试状态**: ⏳ 待测试
