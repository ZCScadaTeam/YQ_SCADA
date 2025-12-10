# RFID读取功能码修复说明

## 问题描述
RFID测试界面读取不到数据，原因是使用了错误的Modbus功能码。

## 问题根源

### 错误的实现
```csharp
// ❌ 错误：使用功能码3（ReadHoldingRegisters）
_rfid1.Read($"X=3;{startAddress}", (ushort)length)
_rfid2.Read($"X=3;{startAddress}", (ushort)length)
```

### 老程序的实现
老程序使用的是`ReadInputRegisters`方法，对应Modbus功能码4：

```csharp
// 老程序：RfidMod4Helper.cs
public byte[] ReadInputRegistersAsBytes(ushort startingAddress, ushort count)
{
    // 使用功能码4读取输入寄存器
    ushort[] registers = client.ReadInputRegisters(4, startingAddress, count);
    // ...
}
```

### 调用示例
```csharp
// 老程序：MainForm.cs
byte[] DataBIN = TCP.ReadInputRegistersAsBytes(0, 90);  // 从地址0读取90个寄存器
byte 挡位号 = DataBIN[142];  // 偏移142字节
```

## Modbus功能码说明

| 功能码 | 名称 | 说明 | HSL格式 |
|-------|------|------|---------|
| 01 | ReadCoils | 读取线圈状态 | X=1 |
| 02 | ReadDiscreteInputs | 读取离散输入 | X=2 |
| 03 | ReadHoldingRegisters | 读取保持寄存器 | X=3 |
| **04** | **ReadInputRegisters** | **读取输入寄存器** | **X=4** |
| 05 | WriteSingleCoil | 写单个线圈 | X=5 |
| 06 | WriteSingleRegister | 写单个寄存器 | X=6 |
| 15 | WriteMultipleCoils | 写多个线圈 | X=15 |
| 16 | WriteMultipleRegisters | 写多个寄存器 | X=16 |

### RFID设备使用的功能码
- **读取数据**：功能码4（ReadInputRegisters）
- **写入数据**：功能码16（WriteMultipleRegisters）

## 修复方案

### 修改RfidService.cs
将功能码从3改为4：

```csharp
/// <summary>
/// 读取RFID1数据
/// 使用功能码4（ReadInputRegisters）读取输入寄存器
/// </summary>
public async Task<byte[]> ReadRfid1DataAsync(int startAddress, int length)
{
    // ✅ 正确：使用功能码4（ReadInputRegisters）
    var result = await Task.Run(() => 
        _rfid1.Read($"X=4;{startAddress}", (ushort)length));
    
    if (!result.IsSuccess)
    {
        Logger.Error($"RFID1读取失败: {result.Message}");
        throw new Exception($"RFID1读取失败: {result.Message}");
    }
    
    return result.Content;
}

/// <summary>
/// 读取RFID2数据
/// 使用功能码4（ReadInputRegisters）读取输入寄存器
/// </summary>
public async Task<byte[]> ReadRfid2DataAsync(int startAddress, int length)
{
    // ✅ 正确：使用功能码4（ReadInputRegisters）
    var result = await Task.Run(() => 
        _rfid2.Read($"X=4;{startAddress}", (ushort)length));
    
    if (!result.IsSuccess)
    {
        Logger.Error($"RFID2读取失败: {result.Message}");
        throw new Exception($"RFID2读取失败: {result.Message}");
    }
    
    return result.Content;
}
```

## 修改的文件
- `Services/Communication/RfidService.cs`

## 测试验证

### 测试步骤
1. 启动RFID模拟器（如果使用模拟器）
2. 打开RFID测试界面
3. 点击任意预设位置按钮（如"工位一主读取"）
4. 查看读取结果

### 预期结果
- ✅ 成功读取RFID数据
- ✅ 显示原始16进制数据
- ✅ 正确解析挡位号、数量、设备ID等信息
- ✅ 自动填充MES测试参数

### 测试数据示例
```
原始16进制数据:
00 05 00 0A 00 00 00 00 00 00 41 42 43 31 32 33 34 35 36 37 31 41

解析数据:
挡位号: 5
数量: 10
设备ID: ABC1234567
线别: 1
侧边: A
```

## 老程序中的RFID读取位置

### RFID1（TCP）读取位置
| 工位 | 偏移 | 长度 | 方法 |
|------|------|------|------|
| 工位一主 | 2 | 80 | A16() |
| 工位一备用 | 22 | 45 | S7READ22() |
| 工位二分流 | 42 | 80 | A18() |
| 工位二MES | 62 | 80 | A17() |
| 工位三位置3 | 82 | 90 | A173() |
| 工位三位置2 | 102 | 90 | A172() |
| 人工打印 | 122 | 80 | A20() |
| 工位三位置1 | 142 | 90 | A171() |

### RFID2（TCP2）读取位置
| 工位 | 偏移 | 长度 | 方法 |
|------|------|------|------|
| 工位三位置4 | 2 | 75 | A174() |
| 自动收包机工位1 | 32 | 101 | Readplc() |
| 工位三侧边1 | 111 | 95 | AB1() |
| 工位三侧边2 | 141 | 95 | AB2() |
| 自动收包机工位2 | 152 | 182 | Readplc2() |

## HSL库地址格式说明

### 格式
```
X=功能码;起始地址
```

### 示例
```csharp
// 功能码3，从地址0读取100个寄存器
_rfid1.Read("X=3;0", 100)

// 功能码4，从地址0读取100个寄存器
_rfid1.Read("X=4;0", 100)

// 功能码4，从地址142读取90个寄存器
_rfid1.Read("X=4;142", 90)
```

## 相关知识

### 为什么RFID使用功能码4？
1. **输入寄存器**：RFID设备将读取的数据存储在输入寄存器中
2. **只读特性**：输入寄存器通常是只读的，适合传感器数据
3. **标准做法**：大多数RFID/传感器设备使用功能码4

### 功能码3 vs 功能码4
| 特性 | 功能码3（保持寄存器） | 功能码4（输入寄存器） |
|------|---------------------|---------------------|
| 读写 | 可读可写 | 只读 |
| 用途 | 配置参数、控制命令 | 传感器数据、状态信息 |
| 典型应用 | PLC内部变量 | RFID数据、温度传感器 |

### 调试技巧
1. **使用Modbus调试工具**：如Modbus Poll，测试不同功能码
2. **查看设备文档**：确认设备支持的功能码
3. **对比老程序**：参考已有的工作代码
4. **记录日志**：记录读取命令和返回结果

## 编译状态
✅ 修复完成，编译通过

## 测试状态
✅ 待测试（需要RFID设备或模拟器）

## 完成时间
2024年12月10日

## 相关文档
- `RFID测试功能实现总结.md` - RFID测试功能说明
- `RFID连接与读取位置说明.md` - RFID连接配置
- `TestSimulators/RFIDSimulator/RFID模拟器使用说明.md` - 模拟器使用
