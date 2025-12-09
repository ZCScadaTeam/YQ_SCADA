# RFID读取逻辑对比分析

## 一、老程序 vs 新程序对比

### 老程序（MainForm.cs - S7READ方法）

```csharp
// 读取RFID1数据
byte[] DataBIN = TCP.ReadInputRegistersAsBytes(0, 80);

// 解析数据
byte 挡位号 = DataBIN[2];        // 字节偏移2
byte 数量1 = DataBIN[3];         // 字节偏移3
Span<byte> idBytes = DataBIN.AsSpan(10, 10);  // 字节偏移10-19
string deviceId = Encoding.ASCII.GetString(idBytes);
```

**关键点**：
- 从寄存器地址0开始读取80个寄存器
- 返回的字节数组长度：**160字节**（80寄存器 × 2字节/寄存器）
- 挡位号在字节偏移2
- 数量在字节偏移3
- 设备ID在字节偏移10-19（10字节）

### 新程序（FlowControlService.cs - ProcessStation1方法）

```csharp
// 读取RFID1数据（工位一数据从偏移2开始，读取80字节）
var rfidBytes = await _rfidService.ReadRfid1DataAsync(0, 80);

// 解析RFID数据（偏移2）
var gearNumber = rfidBytes[2];
var quantity = rfidBytes[3];
var deviceId = System.Text.Encoding.ASCII.GetString(rfidBytes, 10, 10).Trim('\0', ' ');
```

**RfidService.cs实现**：
```csharp
public async Task<byte[]> ReadRfid1DataAsync(int startAddress, int length)
{
    var result = await Task.Run(() => 
        _rfid1.Read($"X=3;{startAddress}", (ushort)length));
    
    if (!result.IsSuccess)
    {
        Logger.Error($"RFID1读取失败: {result.Message}");
        throw new Exception($"RFID1读取失败: {result.Message}");
    }
    
    return result.Content;
}
```

## 二、关键问题分析

### 问题1：读取长度是否正确？

**答案：有问题！**

#### 老程序的实现
```csharp
// RfidMod4Helper.cs
public byte[] ReadInputRegistersAsBytes(ushort startingAddress, ushort count)
{
    // count = 80，表示读取80个寄存器
    ushort[] registers = client.ReadInputRegisters(4, startingAddress, count);
    
    // 转换为字节数组：80个寄存器 × 2字节 = 160字节
    byte[] bytes = new byte[registers.Length * 2];
    for (int i = 0; i < registers.Length; i++)
    {
        BinaryPrimitives.WriteUInt16BigEndian(bytes.AsSpan(i * 2), registers[i]);
    }
    return bytes;  // 返回160字节
}
```

#### 新程序的实现
```csharp
// HslCommunication的ModbusTcpNet.Read方法
// Read($"X=3;{startAddress}", (ushort)length)
// 这里的length参数含义是什么？

// 根据HSL文档，Read方法的length参数表示：
// - 对于字节读取：读取的字节数
// - 对于寄存器读取：读取的寄存器数量

// 使用 "X=3" 表示读取保持寄存器（功能码0x03）
// length=80 表示读取80个寄存器
// 返回的Content是byte[]，长度应该是 80 × 2 = 160字节
```

**结论**：新程序的读取逻辑**应该是正确的**，但需要验证HSL库的实际行为。

### 问题2：字节偏移是否一致？

| 数据项 | 老程序字节偏移 | 新程序字节偏移 | 是否一致 |
|--------|---------------|---------------|---------|
| 挡位号 | 2 | 2 | ✅ 一致 |
| 数量 | 3 | 3 | ✅ 一致 |
| 设备ID | 10-19 | 10-19 | ✅ 一致 |

**结论**：字节偏移完全一致。

## 三、寄存器地址映射

### 工位一数据结构

| 字节偏移 | 寄存器地址 | 数据项 | 说明 |
|---------|-----------|--------|------|
| 0-1 | 0 | 保留 | 2字节 |
| 2 | 1（高字节） | 挡位号 | 1字节 |
| 3 | 1（低字节） | 数量 | 1字节 |
| 4-9 | 2-4 | 保留 | 6字节 |
| 10-19 | 5-9 | 设备ID | 10字节（ASCII） |

### 寄存器详细说明

```
寄存器0:  [保留高字节] [保留低字节]
寄存器1:  [挡位号]     [数量]
寄存器2:  [保留]       [保留]
寄存器3:  [保留]       [保留]
寄存器4:  [保留]       [保留]
寄存器5:  [ID字符1]    [ID字符2]
寄存器6:  [ID字符3]    [ID字符4]
寄存器7:  [ID字符5]    [ID字符6]
寄存器8:  [ID字符7]    [ID字符8]
寄存器9:  [ID字符9]    [ID字符10]
```

## 四、HSL调试工具模拟指南

### 使用HSL Modbus调试工具模拟RFID服务器

#### 步骤1：启动HSL Modbus Server

1. 打开HSL Modbus调试工具
2. 选择"Modbus TCP Server"模式
3. 设置监听端口：`10502`（对应RFID1）
4. 点击"启动服务器"

#### 步骤2：设置工位一测试数据

**要模拟的数据**：
- 挡位号：5
- 数量：100
- 设备ID：DEV001

**写入寄存器**：

| 寄存器地址 | 十六进制值 | 说明 |
|-----------|-----------|------|
| 0 | 0x0000 | 保留 |
| 1 | 0x0564 | 挡位号5(0x05) + 数量100(0x64) |
| 2 | 0x0000 | 保留 |
| 3 | 0x0000 | 保留 |
| 4 | 0x0000 | 保留 |
| 5 | 0x4445 | 'D'(0x44) + 'E'(0x45) |
| 6 | 0x5630 | 'V'(0x56) + '0'(0x30) |
| 7 | 0x3031 | '0'(0x30) + '1'(0x31) |
| 8 | 0x0000 | 填充 |
| 9 | 0x0000 | 填充 |

#### 步骤3：在HSL工具中写入数据

**方法1：逐个寄存器写入**
```
寄存器地址: 0, 值: 0
寄存器地址: 1, 值: 1380 (十进制，等于0x0564)
寄存器地址: 2, 值: 0
寄存器地址: 3, 值: 0
寄存器地址: 4, 值: 0
寄存器地址: 5, 值: 17477 (十进制，等于0x4445)
寄存器地址: 6, 值: 22064 (十进制，等于0x5630)
寄存器地址: 7, 值: 12337 (十进制，等于0x3031)
寄存器地址: 8, 值: 0
寄存器地址: 9, 值: 0
```

**方法2：批量写入（推荐）**
```
起始地址: 0
寄存器数量: 10
数据（十六进制）: 00 00 05 64 00 00 00 00 00 00 44 45 56 30 30 31 00 00 00 00
```

#### 步骤4：验证读取

在你的应用中：
1. 确保配置文件中RFID1地址为：`127.0.0.1:10502`
2. 启动应用
3. 触发工位一读取（设置WePLC的DB1000.0=1）
4. 查看日志输出：
   ```
   工位一 - 设备ID: DEV001 | 挡位号: 5 | 方向: [根据配置] | 数量: 100
   ```

## 五、常见测试场景

### 场景1：测试挡位5（直流）

```
寄存器1 = 0x0564  (挡位5, 数量100)
寄存器5-9 = "DEV001"
```

### 场景2：测试挡位8（侧流）

```
寄存器1 = 0x0864  (挡位8, 数量100)
寄存器5-9 = "DEV002"
```

### 场景3：测试挡位0（RFID异常）

```
寄存器1 = 0x0064  (挡位0, 数量100)
寄存器5-9 = "DEV000"
```
预期结果：应用检测到挡位号为0，触发RFID异常处理

### 场景4：测试不同数量

```
寄存器1 = 0x05FF  (挡位5, 数量255)
寄存器5-9 = "DEV003"
```

## 六、工位二测试数据

工位二数据从字节偏移42开始（寄存器21）：

| 寄存器地址 | 十六进制值 | 说明 |
|-----------|-----------|------|
| 21 | 0x0864 | 挡位号8(0x08) + 数量100(0x64) |
| 22-24 | 0x0000 | 保留 |
| 25-29 | ASCII | 设备ID（10字节） |

**HSL工具写入**：
```
起始地址: 21
寄存器数量: 10
数据（十六进制）: 08 64 00 00 00 00 00 00 44 45 56 30 30 32 00 00 00 00
```

## 七、调试技巧

### 1. 验证读取长度

在RfidService.cs中添加日志：
```csharp
public async Task<byte[]> ReadRfid1DataAsync(int startAddress, int length)
{
    var result = await Task.Run(() => 
        _rfid1.Read($"X=3;{startAddress}", (ushort)length));
    
    if (!result.IsSuccess)
    {
        Logger.Error($"RFID1读取失败: {result.Message}");
        throw new Exception($"RFID1读取失败: {result.Message}");
    }
    
    // 添加这行日志
    Logger.Debug($"RFID1读取成功: 请求{length}个寄存器, 返回{result.Content.Length}字节");
    
    return result.Content;
}
```

### 2. 打印原始字节数据

在FlowControlService.cs中添加：
```csharp
var rfidBytes = await _rfidService.ReadRfid1DataAsync(0, 80);
_logger.Debug($"RFID原始数据（前20字节）: {BitConverter.ToString(rfidBytes, 0, Math.Min(20, rfidBytes.Length))}");
```

### 3. 对比字节偏移

```csharp
_logger.Debug($"字节[2]={rfidBytes[2]}, 字节[3]={rfidBytes[3]}");
_logger.Debug($"字节[10-19]={Encoding.ASCII.GetString(rfidBytes, 10, 10)}");
```

## 八、总结

### 新程序实现是否正确？

**基本正确**，但有一个潜在问题需要验证：

1. ✅ 字节偏移完全一致
2. ✅ 数据解析逻辑一致
3. ⚠️ 需要验证HSL库的Read方法返回的字节数组长度

### 使用HSL工具测试的关键点

1. **寄存器地址1**是关键：高字节=挡位号，低字节=数量
2. **寄存器地址5-9**存储设备ID（10个ASCII字符）
3. 写入时注意**大端序**（高字节在前）
4. 测试时先写入简单数据（如挡位5），验证读取正确后再测试复杂场景

### 推荐测试流程

1. 启动HSL Modbus Server（端口10502）
2. 写入寄存器1 = 0x0564（挡位5，数量100）
3. 写入寄存器5-9 = "DEV001"
4. 启动应用，查看日志确认读取到的数据
5. 如果数据正确，继续测试其他挡位和场景
