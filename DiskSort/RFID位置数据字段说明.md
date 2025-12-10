# RFID位置数据字段说明

## 问题说明
在RFID测试界面中，某些位置（如工位1、工位2）不显示线别和侧边，而自动收包机工位2显示完整数据。这是**正常现象**，因为不同位置的数据字段不同。

## 数据字段分类

### 类型1：基础数据（无线别侧边）
这些位置只包含基础的3个字段：
- 挡位号（1字节）
- 数量（1字节）
- 设备ID（10字节）

**包含的位置：**
1. ✅ 工位一主读取（RFID1，偏移2）
2. ✅ 工位一备用读取（RFID1，偏移22）
3. ✅ 工位二分流（RFID1，偏移42）
4. ✅ 工位二MES打印（RFID1，偏移62）
5. ✅ 工位三位置1（RFID1，偏移142）
6. ✅ 工位三位置2（RFID1，偏移102）
7. ✅ 工位三位置3（RFID1，偏移82）
8. ✅ 工位三位置4（RFID2，偏移2）
9. ✅ 人工打印（RFID1，偏移122）

### 类型2：完整数据（含线别侧边）
这些位置包含完整的5个字段：
- 挡位号（1字节）
- 数量（1字节）
- 设备ID（10字节）
- 线别（1字节）
- 侧边（1字节）

**包含的位置：**
1. ✅ 自动收包机工位1（RFID2，偏移32）
2. ✅ 自动收包机工位2（RFID2，偏移152）

### 类型3：特殊位置（仅侧边）
这些位置只用于读取侧边信息：
- 侧边（1字节）

**包含的位置：**
1. ✅ 工位三侧边1（RFID2，偏移111）
2. ✅ 工位三侧边2（RFID2，偏移141）

## 老程序验证

### 工位一主读取（A16方法）
```csharp
byte[] DataBIN = TCP.ReadInputRegistersAsBytes(0, 80);
byte 挡位号 = DataBIN[2];
byte 数量1 = DataBIN[3];
Span<byte> idBytes = DataBIN.AsSpan(10, 10);
string deviceId = Encoding.ASCII.GetString(idBytes);
// ❌ 没有读取线别和侧边
```

### 自动收包机工位1（Readplc方法）
```csharp
byte[] DataBIN = TCP2.ReadInputRegistersAsBytes(0, 90);
byte 挡位号 = DataBIN[32];
byte 数量1 = DataBIN[33];
Span<byte> idBytes = DataBIN.AsSpan(40, 10);
string ID = Encoding.ASCII.GetString(idBytes);
Span<byte> liens = DataBIN.AsSpan(50, 1);      // ✅ 有线别
string lien = Encoding.ASCII.GetString(liens);
Span<byte> Sides = DataBIN.AsSpan(51, 1);      // ✅ 有侧边
string Side = Encoding.ASCII.GetString(Sides);
```

### 自动收包机工位2（Readplc2方法）
```csharp
byte[] DataBIN = TCP2.ReadInputRegistersAsBytes(0, 182);
byte 挡位号 = DataBIN[152];
byte 数量1 = DataBIN[153];
Span<byte> idBytes = DataBIN.AsSpan(160, 10);
string ID = Encoding.ASCII.GetString(idBytes);
Span<byte> liens = DataBIN.AsSpan(170, 1);     // ✅ 有线别
string lien = Encoding.ASCII.GetString(liens);
Span<byte> Sides = DataBIN.AsSpan(171, 1);     // ✅ 有侧边
string Side = Encoding.ASCII.GetString(Sides);
```

## 为什么有些位置没有线别和侧边？

### 业务原因
1. **工位一、工位二**：这些工位主要用于分流判断，只需要知道挡位号和设备ID即可
2. **工位三**：工位三的4个位置也只需要基础信息进行流向控制
3. **自动收包机**：自动收包机需要完整的线别和侧边信息用于后续处理和记录

### 数据流向
```
工位一/工位二 → 只需挡位号判断流向 → 无需线别侧边
工位三 → 只需挡位号判断流向 → 无需线别侧边
自动收包机 → 需要完整信息记录 → 需要线别侧边
```

## RFID测试界面更新

### 预设位置描述已更新
```csharp
// 无线别侧边的位置
PresetPositions.Add(new RfidPresetPosition
{
    Name = "工位一主读取",
    Device = "RFID1",
    Offset = 2,
    Length = 80,
    Description = "偏移2: 挡位号、数量、设备ID(10字节) [无线别侧边]"
});

// 有线别侧边的位置
PresetPositions.Add(new RfidPresetPosition
{
    Name = "自动收包机工位1",
    Device = "RFID2",
    Offset = 32,
    Length = 101,
    Description = "偏移32: 挡位号、数量、设备ID(10字节)、线别、侧边 [完整数据]"
});

// 特殊位置（仅侧边）
PresetPositions.Add(new RfidPresetPosition
{
    Name = "工位三侧边1",
    Device = "RFID2",
    Offset = 111,
    Length = 95,
    Description = "偏移111: 仅侧边信息 [特殊位置]"
});
```

## 解析逻辑说明

### ParseRfidData方法
```csharp
// 基础字段（所有位置都有）
var gearNumber = data[0];
var quantity = data[1];
var deviceId = Encoding.ASCII.GetString(data, 8, 10);

// 可选字段（只有部分位置有）
if (data.Length >= 19)
{
    var line = Encoding.ASCII.GetString(data, 18, 1);
    if (!string.IsNullOrWhiteSpace(line))
    {
        sb.AppendLine($"线别: {line}");  // 只有有数据时才显示
    }
}

if (data.Length >= 20)
{
    var side = Encoding.ASCII.GetString(data, 19, 1);
    if (!string.IsNullOrWhiteSpace(side))
    {
        sb.AppendLine($"侧边: {side}");  // 只有有数据时才显示
    }
}
```

## 测试验证

### 测试场景1：工位一主读取
**预期结果：**
```
挡位号: 5
数量: 10
设备ID: ABC1234567
（无线别和侧边显示）
```

### 测试场景2：自动收包机工位2
**预期结果：**
```
挡位号: 5
数量: 10
设备ID: ABC1234567
线别: 1
侧边: A
```

### 测试场景3：工位三侧边1
**预期结果：**
```
（可能只显示侧边信息）
侧边: A
```

## 数据写入建议

### 基础位置（无线别侧边）
写入数据时只需要填充前18字节：
```
字节0: 挡位号
字节1: 数量
字节2-7: 保留（可填0）
字节8-17: 设备ID
字节18-19: 可不填或填0
```

### 完整位置（含线别侧边）
写入数据时需要填充完整20字节：
```
字节0: 挡位号
字节1: 数量
字节2-7: 保留（可填0）
字节8-17: 设备ID
字节18: 线别（如'1'）
字节19: 侧边（如'A'）
```

## 总结

✅ **这是正常现象，不是Bug**

不同位置的数据字段不同是由业务需求决定的：
- 大部分位置只需要基础信息（挡位号、数量、设备ID）
- 只有自动收包机需要完整信息（包含线别和侧边）
- 工位三侧边位置是特殊用途（只读取侧边）

RFID测试界面已经正确实现了这个逻辑：
- 有数据的字段会显示
- 没有数据的字段不显示（或显示为空）
- 预设位置描述已标注清楚

## 完成时间
2024年12月10日

## 相关文档
- `RFID数据布局修复说明.md` - 数据布局详细说明
- `自动流程RFID解析验证总结.md` - 业务服务验证
- `RFID测试功能实现总结.md` - 测试功能说明
