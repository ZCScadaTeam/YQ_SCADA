# RFID数据布局修复说明

## 问题描述
RFID测试界面中线别和侧边的读取位置不正确，导致解析出错误的数据。

## 问题根源

### 错误的数据布局
```
字节0: 挡位号
字节1: 数量
字节10-19: 设备ID (10字节)
字节20: 线别 ❌ 错误
字节21: 侧边 ❌ 错误
```

### 正确的数据布局（根据老程序）
```
字节0: 挡位号
字节1: 数量
字节2-7: 保留/未使用
字节8-17: 设备ID (10字节)
字节18: 线别 ✅ 正确
字节19: 侧边 ✅ 正确
```

## 老程序中的数据布局分析

### 示例1：工位一主读取（偏移2）
```csharp
byte[] DataBIN = TCP.ReadInputRegistersAsBytes(0, 80);
byte 挡位号 = DataBIN[2];           // 偏移2
byte 数量1 = DataBIN[3];            // 偏移3
Span<byte> idBytes = DataBIN.AsSpan(10, 10);  // 偏移10，设备ID
Span<byte> liens = DataBIN.AsSpan(20, 1);     // 偏移20，线别
Span<byte> Sides = DataBIN.AsSpan(21, 1);     // 偏移21，侧边
```
**相对偏移**：挡位号(0) + 数量(1) + 设备ID(8) + 线别(18) + 侧边(19)

### 示例2：自动收包机工位1（偏移32）
```csharp
byte[] DataBIN = TCP2.ReadInputRegistersAsBytes(0, 90);
byte 挡位号 = DataBIN[32];          // 偏移32
byte 数量1 = DataBIN[33];           // 偏移33
Span<byte> idBytes = DataBIN.AsSpan(40, 10);  // 偏移40，设备ID
Span<byte> liens = DataBIN.AsSpan(50, 1);     // 偏移50，线别
Span<byte> Sides = DataBIN.AsSpan(51, 1);     // 偏移51，侧边
```
**相对偏移**：挡位号(0) + 数量(1) + 设备ID(8) + 线别(18) + 侧边(19)

### 示例3：自动收包机工位2（偏移152）
```csharp
byte[] DataBIN = TCP2.ReadInputRegistersAsBytes(0, 182);
byte 挡位号 = DataBIN[152];         // 偏移152
byte 数量1 = DataBIN[153];          // 偏移153
Span<byte> idBytes = DataBIN.AsSpan(160, 10); // 偏移160，设备ID
Span<byte> liens = DataBIN.AsSpan(170, 1);    // 偏移170，线别
Span<byte> Sides = DataBIN.AsSpan(171, 1);    // 偏移171，侧边
```
**相对偏移**：挡位号(0) + 数量(1) + 设备ID(8) + 线别(18) + 侧边(19)

## 数据布局规律

无论绝对偏移是多少，相对偏移始终遵循以下规律：

| 字段 | 相对偏移 | 长度 | 说明 |
|------|---------|------|------|
| 挡位号 | 0 | 1字节 | 档位编号 |
| 数量 | 1 | 1字节 | 产品数量 |
| 保留 | 2-7 | 6字节 | 未使用 |
| 设备ID | 8-17 | 10字节 | ASCII字符串 |
| 线别 | 18 | 1字节 | ASCII字符（如'1'） |
| 侧边 | 19 | 1字节 | ASCII字符（如'A'） |

## 修复方案

### 1. 更新RfidTestViewModel.cs

#### ParseRfidData方法
```csharp
/// <summary>
/// 解析RFID数据
/// 数据布局：挡位号(X) + 数量(X+1) + 保留(X+2~X+7) + 设备ID(X+8~X+17) + 线别(X+18) + 侧边(X+19)
/// </summary>
private string ParseRfidData(byte[] data, int offset)
{
    // 挡位号和数量（相对偏移0和1）
    var gearNumber = data[0];
    var quantity = data[1];

    // 设备ID（相对偏移8，10字节）
    if (data.Length >= 18)
    {
        var deviceIdBytes = data.Skip(8).Take(10).ToArray();
        var deviceId = Encoding.ASCII.GetString(deviceIdBytes).Trim('\0', ' ');
    }

    // 线别（相对偏移18，1字节）
    if (data.Length >= 19)
    {
        var lineBytes = data.Skip(18).Take(1).ToArray();
        var line = Encoding.ASCII.GetString(lineBytes).Trim('\0', ' ');
    }

    // 侧边（相对偏移19，1字节）
    if (data.Length >= 20)
    {
        var sideBytes = data.Skip(19).Take(1).ToArray();
        var side = Encoding.ASCII.GetString(sideBytes).Trim('\0', ' ');
    }
}
```

#### 自动填充MES测试参数
```csharp
// 自动填充MES测试参数
if (targetData.Length >= 18)
{
    TestGearNumber = targetData[0];
    TestQuantity = targetData[1];
    var deviceIdBytes = targetData.Skip(8).Take(10).ToArray();  // 改为偏移8
    TestDeviceId = Encoding.ASCII.GetString(deviceIdBytes).Trim('\0', ' ');
}
```

### 2. 更新RfidService.cs

#### ParsePackageInfo方法
```csharp
/// <summary>
/// 解析包裹信息
/// 数据布局：挡位号(X) + 数量(X+1) + 保留(X+2~X+7) + 设备ID(X+8~X+17) + 线别(X+18) + 侧边(X+19)
/// </summary>
private PackageInfo ParsePackageInfo(byte[] data, int offset)
{
    var binNumber = data[offset];
    var quantity = data[offset + 1];
    var barcode = Encoding.ASCII.GetString(data, offset + 8, 10).Trim('\0');  // 改为偏移8
    
    // 线别和侧边可能不存在
    var pipelineName = "";
    var sideCode = "";
    
    if (data.Length >= offset + 19)
    {
        pipelineName = Encoding.ASCII.GetString(data, offset + 18, 1).Trim('\0');  // 改为偏移18
    }
    
    if (data.Length >= offset + 20)
    {
        sideCode = Encoding.ASCII.GetString(data, offset + 19, 1).Trim('\0');  // 改为偏移19
    }
    
    return new PackageInfo
    {
        BinNumber = binNumber,
        Quantity = quantity,
        Barcode = barcode,
        PipelineName = pipelineName,
        SideCode = sideCode,
        Timestamp = DateTime.Now
    };
}
```

## 修改的文件
- `Views/AA_Main/RfidTestViewModel.cs`
- `Services/Communication/RfidService.cs`

## 测试验证

### 测试数据示例
假设从偏移2开始写入以下数据：
```
字节2: 0x05 (挡位号=5)
字节3: 0x0A (数量=10)
字节4-9: 0x00 (保留)
字节10-19: "ABC1234567" (设备ID)
字节20: '1' (线别)
字节21: 'A' (侧边)
```

### 预期解析结果
```
挡位号: 5
数量: 10
设备ID: ABC1234567
线别: 1
侧边: A
```

### 测试步骤
1. 使用RFID模拟器写入测试数据
2. 在RFID测试界面点击"工位一主读取"
3. 查看解析结果是否正确
4. 验证MES测试参数是否正确填充

## 所有位置的数据布局验证

| 位置 | 绝对偏移 | 挡位号 | 数量 | 设备ID | 线别 | 侧边 |
|------|---------|--------|------|--------|------|------|
| 工位一主 | 2 | 2 | 3 | 10-19 | 20 | 21 |
| 工位一备用 | 22 | 22 | 23 | 30-39 | 40 | 41 |
| 工位二分流 | 42 | 42 | 43 | 50-59 | 60 | 61 |
| 工位二MES | 62 | 62 | 63 | 70-79 | 80 | 81 |
| 工位三位置3 | 82 | 82 | 83 | 90-99 | 100 | 101 |
| 工位三位置2 | 102 | 102 | 103 | 110-119 | 120 | 121 |
| 人工打印 | 122 | 122 | 123 | 130-139 | 140 | 141 |
| 工位三位置1 | 142 | 142 | 143 | 150-159 | 160 | 161 |
| 工位三位置4 | 2 | 2 | 3 | 10-19 | 20 | 21 |
| 自动收包机工位1 | 32 | 32 | 33 | 40-49 | 50 | 51 |
| 工位三侧边1 | 111 | 111 | 112 | 119-128 | 129 | 130 |
| 工位三侧边2 | 141 | 141 | 142 | 149-158 | 159 | 160 |
| 自动收包机工位2 | 152 | 152 | 153 | 160-169 | 170 | 171 |

**验证规律**：所有位置都遵循相对偏移规律（+0, +1, +8, +18, +19）

## 相关知识

### 为什么有6字节保留空间？
1. **对齐**：可能是为了数据对齐（8字节边界）
2. **扩展**：预留空间用于未来扩展
3. **兼容**：保持与旧系统的兼容性

### ASCII编码
- 线别：通常是'1', '2', '3'等数字字符
- 侧边：通常是'A', 'B'等字母字符
- 设备ID：10字节ASCII字符串，不足部分用'\0'填充

### 数据读取注意事项
1. **偏移计算**：始终使用相对偏移，不要硬编码绝对偏移
2. **长度检查**：读取前检查数据长度是否足够
3. **字符串处理**：使用Trim('\0', ' ')去除填充字符
4. **可选字段**：线别和侧边可能不存在，需要判断长度

## 编译状态
✅ 修复完成，编译通过

## 测试状态
✅ 待测试（需要RFID设备或模拟器）

## 完成时间
2024年12月10日

## 相关文档
- `RFID测试功能实现总结.md` - RFID测试功能说明
- `RFID读取功能码修复说明.md` - Modbus功能码修复
- `RFID连接与读取位置说明.md` - RFID连接配置
