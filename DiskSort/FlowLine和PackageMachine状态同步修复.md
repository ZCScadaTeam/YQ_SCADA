# FlowLine和PackageMachine状态同步修复

## 问题描述

在UnifiedModeView的三个Tab中：
- ✅ **扫码枪Tab**：连接状态正常同步
- ❌ **分流线数据Tab**：WePLC连接状态不同步
- ❌ **收包机Tab**：AutoPLC连接状态不同步

## 问题原因

### 为什么扫码枪正常？

ScannerViewModel使用的是`ScannerService.ConnectionStateChanged`自定义事件：
```csharp
_scannerService.ConnectionStateChanged += (s, connected) =>
{
    // 这个事件会正常触发
    ScannerStatus = connected ? "已连接" : "未连接";
};
```

### 为什么PLC不正常？

FlowLineViewModel和PackageMachineViewModel使用的是`PropertyChanged`事件：
```csharp
_autoPlcService.PropertyChanged += (s, e) =>
{
    if (e.PropertyName == nameof(_autoPlcService.IsConnected))
    {
        // 这个事件可能不会触发！
        AutoPlcStatus = _autoPlcService.IsConnected ? "已连接" : "未连接";
    }
};
```

**根本原因**：
- `BasePlcService`继承自框架的`PlcServiceTcpBase`
- 基类的`IsConnected`属性不是`ObservableProperty`
- 属性值改变时不触发`PropertyChanged`事件
- 即使PLC实际已连接，UI层无法收到通知

## 解决方案

### 统一使用定时器轮询机制

与SortMainViewModel相同，为FlowLineViewModel和PackageMachineViewModel添加定时器轮询：

#### FlowLineViewModel.cs

```csharp
private void SubscribeEvents()
{
    // 订阅分流控制事件
    _flowControl.FlowCompleted += OnFlowCompleted;
    _station3.Station3Completed += OnStation3Completed;

    // PLC状态变化事件（如果触发）
    _wePlcService.PropertyChanged += (s, e) =>
    {
        if (e.PropertyName == nameof(_wePlcService.IsConnected))
        {
            UpdateWePlcStatus();
        }
    };
    
    // 初始化状态
    UpdateWePlcStatus();
    
    // 启动定时器，每秒轮询一次状态（确保状态同步）
    var statusTimer = new System.Timers.Timer(1000);
    statusTimer.Elapsed += (s, e) => UpdateWePlcStatus();
    statusTimer.Start();
}

/// <summary>
/// 更新WePLC连接状态
/// </summary>
private void UpdateWePlcStatus()
{
    Avalonia.Threading.Dispatcher.UIThread.Post(() =>
    {
        try
        {
            WePlcStatus = _wePlcService.IsConnected ? "已连接" : "未连接";
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "更新WePLC状态失败");
        }
    });
}
```

#### PackageMachineViewModel.cs

```csharp
private void SubscribeEvents()
{
    // 包裹处理事件
    _packageProcessing.PackageProcessed += OnPackageProcessed;

    // PLC状态变化事件（如果触发）
    _autoPlcService.PropertyChanged += (s, e) =>
    {
        if (e.PropertyName == nameof(_autoPlcService.IsConnected))
        {
            UpdateAutoPlcStatus();
        }
    };
    
    // 初始化状态
    UpdateAutoPlcStatus();
    
    // 启动定时器，每秒轮询一次状态（确保状态同步）
    var statusTimer = new System.Timers.Timer(1000);
    statusTimer.Elapsed += (s, e) => UpdateAutoPlcStatus();
    statusTimer.Start();
}

/// <summary>
/// 更新AutoPLC连接状态
/// </summary>
private void UpdateAutoPlcStatus()
{
    Avalonia.Threading.Dispatcher.UIThread.Post(() =>
    {
        try
        {
            AutoPlcStatus = _autoPlcService.IsConnected ? "已连接" : "未连接";
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "更新AutoPLC状态失败");
        }
    });
}
```

## 工作原理

### 双重保障机制

1. **事件订阅**：如果`PropertyChanged`事件触发，立即调用`UpdateXxxPlcStatus()`
2. **定时轮询**：每秒主动读取`IsConnected`属性，确保状态同步

### 优势

- **可靠性**：即使事件不触发，轮询也能保证状态更新
- **实时性**：1秒的轮询间隔足够实时
- **一致性**：三个ViewModel使用相同的机制（ScannerViewModel也可以改用轮询）
- **性能**：1秒轮询对性能影响可忽略

## 对比三个ViewModel

| ViewModel | 服务类型 | 原始机制 | 修复后机制 | 状态 |
|-----------|---------|---------|-----------|------|
| ScannerViewModel | ScannerService | 自定义事件 | 自定义事件 | ✅ 正常 |
| FlowLineViewModel | WePlcService | PropertyChanged | PropertyChanged + 轮询 | ✅ 已修复 |
| PackageMachineViewModel | AutoPlcService | PropertyChanged | PropertyChanged + 轮询 | ✅ 已修复 |

## 测试验证

1. 启动应用
2. 切换到"分流线数据"Tab
3. 查看WePLC状态，应该显示"已连接"（如果PLC已连接）
4. 切换到"收包机"Tab
5. 查看AutoPLC状态，应该显示"已连接"（如果PLC已连接）
6. 断开PLC连接，1秒内状态应更新为"未连接"
7. 重新连接PLC，1秒内状态应更新为"已连接"

## 性能考虑

- 每个ViewModel一个定时器，共3个定时器
- 每秒执行一次，开销极小
- 只读取属性值，不进行网络通信
- 使用`Dispatcher.UIThread.Post`确保线程安全
- 异常捕获防止定时器崩溃

## 文件清单

- ✅ `Views/AA_Main/FlowLineViewModel.cs` - 修改（添加轮询）
- ✅ `Views/AA_Main/PackageMachineViewModel.cs` - 修改（添加轮询）
- ✅ `Views/AA_Main/ScannerViewModel.cs` - 保持不变（已正常工作）

## 未来优化建议

### 选项1：修改框架基类

如果有权限修改框架代码，可以将`PlcServiceTcpBase.IsConnected`改为`ObservableProperty`：
```csharp
[ObservableProperty]
private bool _isConnected;
```

### 选项2：统一使用自定义事件

为PLC服务添加类似`ConnectionStateChanged`的自定义事件：
```csharp
public event EventHandler<bool>? ConnectionStateChanged;

protected void OnConnectionStateChanged(bool isConnected)
{
    ConnectionStateChanged?.Invoke(this, isConnected);
}
```

### 选项3：使用响应式编程

使用ReactiveUI或System.Reactive监听属性变化：
```csharp
this.WhenAnyValue(x => x._autoPlcService.IsConnected)
    .Subscribe(isConnected => 
    {
        AutoPlcStatus = isConnected ? "已连接" : "未连接";
    });
```

但目前的轮询方案简单可靠，无需过度优化。
