# RFID测试界面MES拦截功能添加说明

## 功能概述
在RFID测试界面添加了MES拦截接口测试功能，可以使用读取的RFID数据直接测试MES拦截接口的响应。

## 修改内容

### 1. RfidTestViewModel.cs 更新

#### 新增依赖注入
```csharp
private readonly MesInterceptionService _mesInterceptionService;

public RfidTestViewModel(
    [Inject(Name = "@RfidTest")] AppLogger logger,
    RfidService rfidService,
    MesInterceptionService mesInterceptionService)  // 新增
```

#### 新增属性
```csharp
[ObservableProperty]
private bool _isTesting = false;  // 测试中标志

// MES拦截测试参数
[ObservableProperty]
private byte _testGearNumber = 0;  // 挡位号

[ObservableProperty]
private string _testDeviceId = "";  // 设备ID

[ObservableProperty]
private byte _testQuantity = 0;  // 数量

[ObservableProperty]
private string _testStation = "RFID测试";  // 工位

[ObservableProperty]
private string _mesTestResult = "";  // 测试结果
```

#### 新增命令方法

##### 1. TestMesInterceptionAsync - 测试MES拦截接口
```csharp
[RelayCommand]
private async Task TestMesInterceptionAsync()
{
    // 参数验证
    if (TestGearNumber == 0) { ... }
    if (string.IsNullOrWhiteSpace(TestDeviceId)) { ... }
    
    // 调用MES拦截接口
    var needIntercept = await _mesInterceptionService.CheckInterceptionAsync(
        TestGearNumber,
        TestDeviceId,
        TestQuantity,
        TestStation,
        CancellationToken.None);
    
    // 显示结果
    var resultText = needIntercept ? "需要侧流拦截" : "直流放行";
    var resultIcon = needIntercept ? "⚠️" : "✅";
    MesTestResult = $"{resultIcon} {resultText} (耗时: {elapsed:F0}ms)";
    
    // 记录详细日志
    _logger.Info($"=== MES拦截测试结果 ===");
    _logger.Info($"挡位号: {TestGearNumber}");
    _logger.Info($"设备ID: {TestDeviceId}");
    _logger.Info($"数量: {TestQuantity}");
    _logger.Info($"工位: {TestStation}");
    _logger.Info($"结果: {resultText}");
    _logger.Info($"耗时: {elapsed:F0}ms");
}
```

##### 2. 自动填充参数
在`ReadRfidAsync`方法中，读取成功后自动填充MES测试参数：
```csharp
// 自动填充MES测试参数
if (targetData.Length >= 22)
{
    TestGearNumber = targetData[0];
    TestQuantity = targetData[1];
    var deviceIdBytes = targetData.Skip(10).Take(10).ToArray();
    TestDeviceId = Encoding.ASCII.GetString(deviceIdBytes).Trim('\0', ' ');
    
    AddLog($"已自动填充MES测试参数: 挡位号={TestGearNumber}, 数量={TestQuantity}, 设备ID={TestDeviceId}", LogLevel.Info);
}
```

### 2. RfidTestView.axaml 界面更新

#### 左侧面板改为可滚动
```xml
<ScrollViewer VerticalScrollBarVisibility="Auto">
    <Grid>
        <!-- 预设位置 -->
        <!-- 自定义读取 -->
        <!-- 分隔线 -->
        <!-- MES拦截测试 -->
    </Grid>
</ScrollViewer>
```

#### 新增MES拦截测试区域
```xml
<!-- 分隔线 -->
<Border Grid.Row="3" Height="1" Background="{StaticResource Brush.Border}" 
        Margin="0,20,0,20" />

<!-- MES拦截测试 -->
<StackPanel Grid.Row="4" Spacing="8">
    <TextBlock Text="MES拦截测试" FontSize="15" FontWeight="SemiBold" />
    <TextBlock Text="读取RFID后自动填充参数" FontSize="11" />
    
    <!-- 挡位号输入 -->
    <NumericUpDown Value="{Binding TestGearNumber}" 
                   Minimum="0" Maximum="255" />
    
    <!-- 设备ID输入 -->
    <TextBox Text="{Binding TestDeviceId}" 
             Watermark="10字节设备ID" />
    
    <!-- 数量输入 -->
    <NumericUpDown Value="{Binding TestQuantity}" 
                   Minimum="0" Maximum="255" />
    
    <!-- 工位输入 -->
    <TextBox Text="{Binding TestStation}" 
             Watermark="工位名称" />
    
    <!-- 测试结果显示 -->
    <Border Background="#F5F5F5" CornerRadius="4" Padding="12,8" 
            IsVisible="{Binding MesTestResult, Converter={x:Static StringConverters.IsNotNullOrEmpty}}">
        <TextBlock Text="{Binding MesTestResult}" 
                   FontSize="13" FontWeight="SemiBold" />
    </Border>
</StackPanel>

<!-- MES测试按钮 -->
<Button Grid.Row="5" Content="测试MES拦截接口" 
        Command="{Binding TestMesInterceptionCommand}"
        IsEnabled="{Binding !IsTesting}"
        Background="{StaticResource Brush.Warning}" />
```

## 使用流程

### 方法1：使用预设位置测试
1. 点击左侧预设位置列表中的任意位置按钮
2. 系统自动读取RFID数据并解析
3. 自动填充MES测试参数（挡位号、设备ID、数量）
4. 检查参数是否正确，可手动修改
5. 点击"测试MES拦截接口"按钮
6. 查看测试结果和日志

### 方法2：使用自定义读取测试
1. 选择RFID设备（RFID1或RFID2）
2. 输入起始偏移和读取长度
3. 点击"读取RFID数据"按钮
4. 系统自动填充MES测试参数
5. 检查参数是否正确，可手动修改
6. 点击"测试MES拦截接口"按钮
7. 查看测试结果和日志

### 方法3：手动输入参数测试
1. 直接在MES拦截测试区域输入参数：
   - 挡位号（0-255）
   - 设备ID（10字节字符串）
   - 数量（0-255）
   - 工位（默认"RFID测试"）
2. 点击"测试MES拦截接口"按钮
3. 查看测试结果和日志

## 测试结果说明

### 结果显示格式
```
✅ 直流放行 (耗时: 123ms)
⚠️ 需要侧流拦截 (耗时: 156ms)
❌ 测试失败：挡位号不能为0
❌ 测试异常: Connection timeout
```

### 日志记录
测试时会记录详细的日志信息：
```
=== MES拦截测试结果 ===
挡位号: 5
设备ID: ABC1234567
数量: 10
工位: RFID测试
结果: 直流放行
耗时: 123ms
========================
```

## MES拦截接口说明

### 接口地址
```
POST /oqc/autoPackLineInterception
```

### 请求参数
```csharp
{
    "Bin": "5",              // 挡位号（字符串）
    "BinUId": "ABC1234567",  // 设备ID
    "DeviceTime": "2024-12-10T10:30:00",  // 设备时间
    "Station": "RFID测试",   // 工位
    "Pipeline": "1",         // 线别（固定"1"）
    "Side": "A",             // 侧边（固定"A"）
    "Sum": "10",             // 数量（字符串）
    "Count": "10"            // 计数（固定"10"）
}
```

### 响应结果
```csharp
{
    "Code": "200",
    "Message": "ok",         // "ok"=需要拦截, 其他=直流放行
    "Data": ""
}
```

### 判断逻辑
- `Message == "ok"` → 需要侧流拦截（返回true）
- `Message != "ok"` → 直流放行（返回false）
- 接口失败或异常 → 默认直流放行（返回false）

## 参数验证

### 必填参数
1. **挡位号**：不能为0
2. **设备ID**：不能为空

### 可选参数
1. **数量**：默认0
2. **工位**：默认"RFID测试"

## 界面布局

### 左侧面板（300px，可滚动）
```
┌─────────────────────────┐
│ 预设位置                │
│ [工位一主读取]          │
│ [工位一备用读取]        │
│ ...                     │
├─────────────────────────┤
│ 自定义读取              │
│ RFID设备: [RFID1 ▼]    │
│ 起始偏移: [0]           │
│ 读取长度: [100]         │
│ [读取RFID数据]          │
├─────────────────────────┤
│ MES拦截测试             │
│ 挡位号: [5]             │
│ 设备ID: [ABC1234567]    │
│ 数量: [10]              │
│ 工位: [RFID测试]        │
│ ✅ 直流放行 (123ms)     │
│ [测试MES拦截接口]       │
└─────────────────────────┘
```

### 右侧面板（自适应）
- 上部：读取结果（原始数据、解析数据）
- 下部：历史记录和日志

## 技术实现

### 1. 依赖注入
```csharp
// Program.cs中已注册
app.IOC.AddSingleton<MesInterceptionService>();
app.IOC.AddSingleton<RfidTestViewModel>();
```

### 2. 异步调用
```csharp
var needIntercept = await _mesInterceptionService.CheckInterceptionAsync(
    TestGearNumber,
    TestDeviceId,
    TestQuantity,
    TestStation,
    CancellationToken.None);
```

### 3. UI线程安全
```csharp
// 所有UI更新使用Dispatcher
Avalonia.Threading.Dispatcher.UIThread.Post(() =>
{
    // UI更新代码
});
```

### 4. 性能监控
```csharp
var startTime = DateTime.Now;
// ... 调用接口 ...
var elapsed = (DateTime.Now - startTime).TotalMilliseconds;
```

## 测试场景

### 场景1：正常拦截测试
1. 读取工位三位置1的RFID数据
2. 自动填充参数（挡位号=5, 设备ID=ABC1234567, 数量=10）
3. 点击测试按钮
4. 预期结果：根据MES配置返回拦截或放行

### 场景2：边界值测试
1. 挡位号=0 → 应提示"挡位号不能为0"
2. 设备ID为空 → 应提示"设备ID不能为空"
3. 挡位号=255 → 正常测试
4. 数量=0 → 正常测试

### 场景3：异常处理测试
1. MES服务未启动 → 应显示"测试异常"并记录日志
2. 网络超时 → 应显示超时信息
3. 接口返回错误 → 应显示错误信息

### 场景4：性能测试
1. 连续测试10次
2. 记录每次耗时
3. 验证平均响应时间

## 日志级别

- **Info**：正常操作（开始测试、测试完成）
- **Success**：测试成功（直流放行）
- **Warning**：需要拦截（侧流拦截）、参数验证失败
- **Error**：接口异常、网络错误

## 注意事项

1. **参数自动填充**：读取RFID后会自动填充参数，但可以手动修改
2. **工位名称**：默认为"RFID测试"，可根据实际情况修改
3. **测试环境**：确保MES服务可访问（正式环境或测试环境）
4. **并发限制**：测试时按钮会禁用，防止重复提交
5. **日志记录**：所有测试都会记录详细日志，便于问题排查

## 编译状态
✅ 所有文件编译通过，无错误

## 完成时间
2024年12月10日

## 参考代码
参考了`Station3Service.cs`第350行的MES拦截调用逻辑：
```csharp
var needIntercept = await _mesInterceptionService.CheckInterceptionAsync(
    gearNumber,
    deviceId,
    quantity,
    $"工位三位置{position}",
    ct);
```
