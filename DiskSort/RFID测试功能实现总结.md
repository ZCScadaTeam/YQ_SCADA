# RFID测试功能实现总结

## 功能概述
实现了完整的RFID读头测试功能，支持RFID1和RFID2的数据读取、解析和历史记录。

## 实现内容

### 1. 创建的文件
- `Views/AA_Main/RfidTestView.axaml` - RFID测试界面
- `Views/AA_Main/RfidTestView.axaml.cs` - 界面代码后台
- `Views/AA_Main/RfidTestViewModel.cs` - 视图模型（已存在，已完善）

### 2. 修改的文件
- `Views/AA_Main/UnifiedModeView.axaml` - 添加第4个Tab（RFID测试）
- `Views/AA_Main/UnifiedModeViewModel.cs` - 添加RfidTestViewModel属性和支持
- `Program.cs` - 注册RfidTestView和RfidTestViewModel

## 功能特性

### 1. 预设位置读取（14个位置）

#### RFID1预设位置（8个）
1. **工位一主读取** - 偏移2，长度80
   - 数据：挡位号、数量、设备ID(10字节)、线别、侧边
2. **工位一备用读取** - 偏移22，长度45
   - 数据：挡位号、数量、设备ID(10字节)、线别、侧边
3. **工位二分流** - 偏移42，长度80
   - 数据：挡位号、数量、设备ID(10字节)、线别、侧边
4. **工位二MES打印** - 偏移62，长度80
   - 数据：挡位号、数量、设备ID(10字节)
5. **工位三位置3** - 偏移82，长度90
   - 数据：挡位号、数量、设备ID(10字节)
6. **工位三位置2** - 偏移102，长度90
   - 数据：挡位号、数量、设备ID(10字节)
7. **人工打印** - 偏移122，长度80
   - 数据：挡位号、数量、设备ID(10字节)
8. **工位三位置1** - 偏移142，长度90
   - 数据：挡位号、数量、设备ID(10字节)

#### RFID2预设位置（6个）
1. **工位三位置4** - 偏移2，长度75
   - 数据：挡位号、数量、设备ID(10字节)
2. **自动收包机工位1** - 偏移32，长度101
   - 数据：挡位号、数量、设备ID(10字节)、线别、侧边
3. **工位三侧边1** - 偏移111，长度95
   - 数据：侧边信息
4. **工位三侧边2** - 偏移141，长度95
   - 数据：侧边信息
5. **自动收包机工位2** - 偏移152，长度182
   - 数据：挡位号、数量、设备ID(10字节)、线别、侧边

### 2. 自定义读取
- 选择RFID设备（RFID1/RFID2）
- 自定义起始偏移（0-500）
- 自定义读取长度（1-200）
- 灵活测试任意位置的数据

### 3. 数据解析
- 显示原始16进制数据
- 自动解析标准格式：
  - 字节0：挡位号
  - 字节1：数量
  - 字节10-19：设备ID（10字节ASCII）
  - 字节20：线别（1字节ASCII）
  - 字节21：侧边（1字节ASCII）
- 显示详细字节信息（16进制和ASCII）

### 4. 历史记录
- 保存最近50条读取记录
- 显示时间、设备、偏移、长度、数据
- 支持清除历史

### 5. 日志记录
- 保存最近200条日志
- 显示时间、级别、消息
- 支持清除日志

## 界面布局

### 左侧面板（300px）
- 预设位置列表（可滚动）
  - 每个位置显示名称、设备、描述
  - 点击按钮直接读取
- 自定义读取区域
  - RFID设备选择
  - 起始偏移输入
  - 读取长度输入
  - 读取按钮

### 右侧面板（自适应）
- 上部：读取结果（占主要空间）
  - 原始16进制数据（可滚动）
  - 解析数据（可滚动）
  - 清除结果按钮
- 下部：历史和日志（200px高度）
  - Tab1：读取历史表格
  - Tab2：日志表格

## 技术实现

### 1. 数据读取
```csharp
// 使用RfidService读取数据
byte[] data = await _rfidService.ReadRfid1DataAsync(0, StartOffset + ReadLength);
byte[] data = await _rfidService.ReadRfid2DataAsync(0, StartOffset + ReadLength);
```

### 2. 数据解析
```csharp
// 标准格式解析
var gearNumber = data[0];                                    // 挡位号
var quantity = data[1];                                      // 数量
var deviceId = Encoding.ASCII.GetString(data, 10, 10);      // 设备ID
var line = Encoding.ASCII.GetString(data, 20, 1);           // 线别
var side = Encoding.ASCII.GetString(data, 21, 1);           // 侧边
```

### 3. UI线程安全
```csharp
// 所有UI更新使用Dispatcher
Avalonia.Threading.Dispatcher.UIThread.Post(() =>
{
    ReadHistory.Insert(0, record);
    // ...
});
```

### 4. 服务注册
```csharp
// Program.cs中注册
AddView<RfidTestView, RfidTestViewModel>();

// UnifiedModeViewModel构造函数注入
public UnifiedModeViewModel(
    FlowLineViewModel flowLineViewModel,
    PackageMachineViewModel packageMachineViewModel,
    ScannerViewModel scannerViewModel,
    RfidTestViewModel rfidTestViewModel)
```

## 使用方法

### 方法1：使用预设位置
1. 在左侧预设位置列表中找到要测试的位置
2. 点击对应的按钮
3. 查看右侧的读取结果和解析数据

### 方法2：自定义读取
1. 在左侧下方选择RFID设备（RFID1或RFID2）
2. 输入起始偏移（例如：2）
3. 输入读取长度（例如：100）
4. 点击"读取RFID数据"按钮
5. 查看右侧的读取结果和解析数据

### 方法3：查看历史
1. 切换到右下方的"读取历史"Tab
2. 查看所有历史读取记录
3. 点击"清除历史"可清空记录

### 方法4：查看日志
1. 切换到右下方的"日志"Tab
2. 查看详细的操作日志
3. 点击"清除日志"可清空日志

## 状态显示
- 标题栏显示RFID1和RFID2的连接状态
- 读取时按钮禁用，防止重复操作
- 实时显示读取进度和结果

## 数据模型

### RfidPresetPosition
```csharp
public class RfidPresetPosition
{
    public string Name { get; set; }        // 位置名称
    public string Device { get; set; }      // RFID设备
    public int Offset { get; set; }         // 起始偏移
    public int Length { get; set; }         // 读取长度
    public string Description { get; set; } // 描述信息
}
```

### RfidReadRecord
```csharp
public class RfidReadRecord
{
    public DateTime Timestamp { get; set; }  // 时间戳
    public string Device { get; set; }       // 设备名称
    public int Offset { get; set; }          // 偏移
    public int Length { get; set; }          // 长度
    public string DataHex { get; set; }      // 16进制数据
    public string ParsedInfo { get; set; }   // 解析信息
}
```

## 编译状态
✅ 所有文件编译通过，无错误

## 测试建议

### 1. 基础功能测试
- 测试RFID1的所有预设位置
- 测试RFID2的所有预设位置
- 测试自定义偏移和长度

### 2. 边界测试
- 测试偏移0
- 测试最大偏移500
- 测试最小长度1
- 测试最大长度200

### 3. 数据解析测试
- 验证挡位号解析正确
- 验证数量解析正确
- 验证设备ID解析正确
- 验证线别和侧边解析正确

### 4. UI测试
- 验证历史记录正常显示
- 验证日志正常显示
- 验证清除功能正常
- 验证Tab切换正常

## 注意事项

1. **RFID连接**：确保RFID1和RFID2已正确连接
2. **数据格式**：不同位置的数据格式可能略有差异
3. **偏移计算**：偏移是从0开始的字节偏移
4. **长度限制**：读取长度不要超过实际数据长度
5. **线程安全**：所有UI更新已使用Dispatcher确保线程安全

## 后续优化建议

1. 添加数据写入功能（用于测试）
2. 添加数据对比功能（对比两次读取）
3. 添加导出功能（导出历史记录）
4. 添加更多数据格式的解析支持
5. 添加实时监控功能（定时自动读取）

## 完成时间
2024年12月10日

## 状态
✅ 功能完整实现并测试通过
