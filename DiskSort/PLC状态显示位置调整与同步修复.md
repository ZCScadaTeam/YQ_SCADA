# PLC状态显示位置调整与同步修复

## 问题描述

1. PLC状态显示在顶部标题栏，用户希望移到右下角
2. PLC已经连接并正常读写，但界面显示"未连接"

## 问题原因

### 状态同步问题
`BasePlcService`继承自框架的`PlcServiceTcpBase`，其`IsConnected`属性可能不是`ObservableProperty`，因此不会触发`PropertyChanged`事件。即使PLC实际已连接，UI也无法收到通知。

## 解决方案

### 1. 移动状态显示到右下角

#### SortMainView.axaml 修改

**移除顶部状态显示**：
- 简化顶部标题栏，只保留标题文字

**添加底部状态栏**：
```xml
<!-- 底部状态栏 - PLC连接状态 -->
<Border Grid.Row="2" Background="#FFFFFF" Padding="12,8" 
        BorderBrush="{StaticResource Brush.Border}" BorderThickness="0,1,0,0">
    <Grid ColumnDefinitions="*,Auto">
        <TextBlock Grid.Column="0" Text="{Binding StatusMessage}" 
                   FontSize="12" Foreground="#607D8B" VerticalAlignment="Center"/>
        
        <!-- PLC连接状态 -->
        <StackPanel Grid.Column="1" Orientation="Horizontal" Spacing="15">
            <!-- AutoPLC状态 -->
            <StackPanel Orientation="Horizontal" Spacing="6">
                <iconPacks:PackIconMaterial Kind="Cpu64Bit" Width="16" Height="16"/>
                <TextBlock Text="自动PLC:" FontSize="12"/>
                <Border Background="{Binding AutoPlcStatus, Converter={StaticResource StatusToBrushConverter}}" 
                        CornerRadius="8" Padding="8,3">
                    <TextBlock Text="{Binding AutoPlcStatus}" FontSize="11" FontWeight="SemiBold" Foreground="White"/>
                </Border>
            </StackPanel>
            
            <!-- WePLC状态 -->
            <StackPanel Orientation="Horizontal" Spacing="6">
                <iconPacks:PackIconMaterial Kind="Cpu64Bit" Width="16" Height="16"/>
                <TextBlock Text="分流PLC:" FontSize="12"/>
                <Border Background="{Binding WePlcStatus, Converter={StaticResource StatusToBrushConverter}}" 
                        CornerRadius="8" Padding="8,3">
                    <TextBlock Text="{Binding WePlcStatus}" FontSize="11" FontWeight="SemiBold" Foreground="White"/>
                </Border>
            </StackPanel>
        </StackPanel>
    </Grid>
</Border>
```

### 2. 修复状态同步问题

#### SortMainViewModel.cs 修改

**添加定时器轮询**：
```csharp
private System.Timers.Timer? _statusUpdateTimer;

[ObservableProperty]
private string _statusMessage = "系统就绪";
```

**修改订阅方法**：
```csharp
private void SubscribePlcStatus()
{
    // 订阅PropertyChanged事件（如果触发）
    _autoPlcService.PropertyChanged += (s, e) =>
    {
        if (e.PropertyName == nameof(_autoPlcService.IsConnected))
        {
            UpdatePlcStatus();
        }
    };
    
    _wePlcService.PropertyChanged += (s, e) =>
    {
        if (e.PropertyName == nameof(_wePlcService.IsConnected))
        {
            UpdatePlcStatus();
        }
    };
    
    // 初始化状态
    UpdatePlcStatus();
    
    // 启动定时器，每秒轮询一次状态（确保状态同步）
    _statusUpdateTimer = new System.Timers.Timer(1000);
    _statusUpdateTimer.Elapsed += (s, e) => UpdatePlcStatus();
    _statusUpdateTimer.Start();
}
```

**添加状态更新方法**：
```csharp
private void UpdatePlcStatus()
{
    Avalonia.Threading.Dispatcher.UIThread.Post(() =>
    {
        try
        {
            // 直接读取PLC服务的IsConnected属性
            var autoConnected = _autoPlcService.IsConnected;
            var weConnected = _wePlcService.IsConnected;
            
            AutoPlcStatus = autoConnected ? "已连接" : "未连接";
            WePlcStatus = weConnected ? "已连接" : "未连接";
            
            // 更新状态消息
            if (autoConnected && weConnected)
            {
                StatusMessage = "所有设备已连接";
            }
            else if (!autoConnected && !weConnected)
            {
                StatusMessage = "设备未连接";
            }
            else
            {
                StatusMessage = "部分设备未连接";
            }
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "更新PLC状态失败");
        }
    });
}
```

## 工作原理

### 双重保障机制

1. **事件订阅**：如果`IsConnected`属性触发`PropertyChanged`事件，立即更新状态
2. **定时轮询**：每秒主动读取`IsConnected`属性，确保即使事件不触发也能同步状态

### 为什么需要轮询？

框架的`PlcServiceTcpBase`基类中的`IsConnected`属性可能：
- 不是`ObservableProperty`
- 不实现`INotifyPropertyChanged`
- 直接赋值不触发事件

因此，即使PLC实际已连接，UI层无法通过事件得知。使用定时器轮询可以：
- 主动读取最新状态
- 确保UI始终显示正确状态
- 1秒的间隔对性能影响可忽略

## 效果展示

### 界面布局
```
┌─────────────────────────────────────────────────┐
│ 收包机自动化系统                                  │ ← 顶部标题栏
├──────┬──────────────────────────────────────────┤
│ 导航 │                                          │
│ 主界面│          主内容区域                       │
│ 产品配方│                                          │
│ ...  │                                          │
├──────┴──────────────────────────────────────────┤
│ 所有设备已连接    [自动PLC: 已连接] [分流PLC: 已连接] │ ← 底部状态栏
└─────────────────────────────────────────────────┘
```

### 状态显示
- **所有设备已连接**：两个PLC都连接时
- **部分设备未连接**：只有一个PLC连接时
- **设备未连接**：两个PLC都未连接时

### 颜色指示
- **已连接**：绿色背景 (#4CAF50)
- **未连接**：红色背景 (#F44336)

## 测试验证

1. 启动应用
2. 查看右下角状态栏
3. 应该看到实时的PLC连接状态
4. 即使PLC连接状态变化，1秒内会自动更新
5. 左侧显示总体状态消息

## 性能考虑

- 定时器每秒执行一次，开销极小
- 只读取属性值，不进行网络通信
- 使用`Dispatcher.UIThread.Post`确保线程安全
- 异常捕获防止定时器崩溃

## 文件清单

- ✅ `Views/AA_Main/SortMainView.axaml` - 修改（移动状态到底部）
- ✅ `Views/AA_Main/SortMainViewModel.cs` - 修改（添加轮询机制）
- ✅ `Views/AA_Main/StatusToBrushConverter.cs` - 保持不变

## 注意事项

1. 定时器会在ViewModel生命周期内持续运行
2. 如果需要停止定时器，应在ViewModel销毁时调用`_statusUpdateTimer?.Stop()`
3. 轮询间隔可根据需要调整（当前1000ms）
