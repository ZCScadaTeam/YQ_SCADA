# 主界面PLC状态显示修复

## 问题描述

主界面（SortMainView）顶部没有显示AutoPLC和WePLC的连接状态。

## 原因分析

1. `SortMainViewModel` 没有PLC状态属性
2. `SortMainView` 顶部标题栏没有状态显示UI
3. 没有订阅PLC服务的连接状态变化事件

## 修复内容

### 1. SortMainViewModel.cs

#### 添加依赖注入
```csharp
private readonly AutoPlcService _autoPlcService;
private readonly WePlcService _wePlcService;
```

#### 添加状态属性
```csharp
[ObservableProperty]
private string _autoPlcStatus = "未连接";

[ObservableProperty]
private string _wePlcStatus = "未连接";
```

#### 添加状态订阅方法
```csharp
private void SubscribePlcStatus()
{
    // AutoPLC状态变化
    _autoPlcService.PropertyChanged += (s, e) =>
    {
        if (e.PropertyName == nameof(_autoPlcService.IsConnected))
        {
            Avalonia.Threading.Dispatcher.UIThread.Post(() =>
            {
                AutoPlcStatus = _autoPlcService.IsConnected ? "已连接" : "未连接";
            });
        }
    };
    
    // WePLC状态变化
    _wePlcService.PropertyChanged += (s, e) =>
    {
        if (e.PropertyName == nameof(_wePlcService.IsConnected))
        {
            Avalonia.Threading.Dispatcher.UIThread.Post(() =>
            {
                WePlcStatus = _wePlcService.IsConnected ? "已连接" : "未连接";
            });
        }
    };
    
    // 初始化状态
    Avalonia.Threading.Dispatcher.UIThread.Post(() =>
    {
        AutoPlcStatus = _autoPlcService.IsConnected ? "已连接" : "未连接";
        WePlcStatus = _wePlcService.IsConnected ? "已连接" : "未连接";
    });
}
```

#### 修改构造函数
在构造函数中注入PLC服务并调用订阅方法：
```csharp
public SortMainViewModel(
    // ... 其他参数
    AutoPlcService autoPlcService,
    WePlcService wePlcService,
    [Inject(Name = "主界面框架")]AppLogger logger
)
{
    // ... 其他初始化
    _autoPlcService = autoPlcService;
    _wePlcService = wePlcService;
    
    // 订阅PLC连接状态变化
    SubscribePlcStatus();
    
    ShowUnifiedModePage();
}
```

### 2. SortMainView.axaml

#### 添加状态转换器资源
```xml
<UserControl.Resources>
    <!-- ... 其他资源 -->
    
    <!-- 状态转换器 -->
    <aaMain:StatusToBrushConverter x:Key="StatusToBrushConverter"/>
</UserControl.Resources>
```

#### 修改顶部标题栏
在标题栏右侧添加PLC状态显示：
```xml
<Border Grid.Row="0" Background="{StaticResource Brush.Primary}" Padding="16,12">
    <Grid ColumnDefinitions="*,Auto">
        <StackPanel Grid.Column="0" Orientation="Horizontal" Spacing="15">
            <TextBlock Text="收包机自动化系统" FontSize="22" FontWeight="Bold" Foreground="White"/>
        </StackPanel>
        
        <!-- PLC连接状态 -->
        <StackPanel Grid.Column="1" Orientation="Horizontal" Spacing="20">
            <!-- AutoPLC状态 -->
            <StackPanel Orientation="Horizontal" Spacing="8">
                <iconPacks:PackIconMaterial Kind="Cpu64Bit" Width="20" Height="20" Foreground="White"/>
                <TextBlock Text="自动PLC:" FontSize="14" Foreground="White"/>
                <Border Background="{Binding AutoPlcStatus, Converter={StaticResource StatusToBrushConverter}}" 
                        CornerRadius="10" Padding="10,4">
                    <TextBlock Text="{Binding AutoPlcStatus}" FontSize="13" FontWeight="SemiBold" Foreground="White"/>
                </Border>
            </StackPanel>
            
            <!-- WePLC状态 -->
            <StackPanel Orientation="Horizontal" Spacing="8">
                <iconPacks:PackIconMaterial Kind="Cpu64Bit" Width="20" Height="20" Foreground="White"/>
                <TextBlock Text="分流PLC:" FontSize="14" Foreground="White"/>
                <Border Background="{Binding WePlcStatus, Converter={StaticResource StatusToBrushConverter}}" 
                        CornerRadius="10" Padding="10,4">
                    <TextBlock Text="{Binding WePlcStatus}" FontSize="13" FontWeight="SemiBold" Foreground="White"/>
                </Border>
            </StackPanel>
        </StackPanel>
    </Grid>
</Border>
```

### 3. StatusToBrushConverter.cs（新建）

创建状态到颜色的转换器：
```csharp
public class StatusToBrushConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is string status)
        {
            return status switch
            {
                "已连接" => new SolidColorBrush(Color.Parse("#4CAF50")), // 绿色
                "未连接" => new SolidColorBrush(Color.Parse("#F44336")), // 红色
                "连接中" => new SolidColorBrush(Color.Parse("#FF9800")), // 橙色
                _ => new SolidColorBrush(Color.Parse("#9E9E9E"))         // 灰色
            };
        }
        
        return new SolidColorBrush(Color.Parse("#9E9E9E"));
    }
}
```

## 效果

修复后，主界面顶部标题栏右侧会显示：

```
收包机自动化系统                    [CPU图标] 自动PLC: [已连接]  [CPU图标] 分流PLC: [已连接]
```

- **已连接**：绿色背景
- **未连接**：红色背景
- **连接中**：橙色背景

状态会实时同步PLC服务的连接状态变化。

## 文件清单

- ✅ `Views/AA_Main/SortMainViewModel.cs` - 修改
- ✅ `Views/AA_Main/SortMainView.axaml` - 修改
- ✅ `Views/AA_Main/StatusToBrushConverter.cs` - 新建

## 测试验证

1. 启动应用
2. 查看主界面顶部标题栏
3. 应该看到两个PLC的连接状态
4. 当PLC连接/断开时，状态应实时更新
5. 颜色应根据状态变化（绿色=已连接，红色=未连接）
