# RFID服务说明文档

## 概述

`RfidService` 负责与RFID读写器通信，读取包裹的挡位号、数量和设备ID信息。支持2个RFID设备，使用Modbus TCP协议。

## 硬件配置

### RFID1（工位一）
- 协议：Modbus TCP
- 默认IP：192.168.1.110
- 默认端口：502
- 从站ID：1

### RFID2（工位二）
- 协议：Modbus TCP
- 默认IP：192.168.1.111
- 默认端口：502
- 从站ID：1

## 数据格式

### RFID数据结构

从RFID读取的原始数据是字节数组，数据格式如下：

```
字节偏移    长度    说明
----------------------------------------
offset+0    1字节   挡位号（Gear Number）
offset+1    1字节   数量（Quantity）
offset+2~7  6字节   保留
offset+8~17 10字节  设备ID（Device ID，ASCII编码）
```

### 不同工位的数据偏移

| 工位 | RFID设备 | 数据偏移 | 说明 |
|------|---------|---------|------|
| 工位一 | RFID1 | 2 | DB1000.0触发 |
| 工位二 | RFID2 | 42 | DB1000.24触发 |
| 工位三位置1 | RFID1 | 142 | DB1000.48触发 |
| 工位三位置2 | RFID1 | 102 | DB1000.50触发 |
| 工位三位置3 | RFID1 | 62 | DB1000.52触发 |
| 工位三位置4 | RFID1 | 22 | DB1000.54触发 |

## 主要方法

### 1. ReadRfid1Async()

读取RFID1数据（工位一）

```csharp
public async Task<RfidData?> ReadRfid1Async(CancellationToken ct = default)
```

**返回值**：
- `RfidData` - 成功读取的数据
- `null` - 读取失败

**使用示例**：
```csharp
var rfidData = await _rfidService.ReadRfid1Async(ct);
if (rfidData != null)
{
    Console.WriteLine($"挡位号: {rfidData.GearNumber}");
    Console.WriteLine($"数量: {rfidData.Quantity}");
    Console.WriteLine($"设备ID: {rfidData.DeviceId}");
}
```

### 2. ReadRfid2Async()

读取RFID2数据（工位二）

```csharp
public async Task<RfidData?> ReadRfid2Async(CancellationToken ct = default)
```

**返回值**：
- `RfidData` - 成功读取的数据
- `null` - 读取失败

**使用示例**：
```csharp
var rfidData = await _rfidService.ReadRfid2Async(ct);
if (rfidData != null)
{
    Console.WriteLine($"挡位号: {rfidData.GearNumber}");
    Console.WriteLine($"数量: {rfidData.Quantity}");
    Console.WriteLine($"设备ID: {rfidData.DeviceId}");
}
```

### 3. ReadRfidDataAsync()

通用读取方法，支持指定RFID设备和数据偏移

```csharp
public async Task<RfidData?> ReadRfidDataAsync(
    int rfidNumber,  // RFID编号（1或2）
    int offset,      // 数据偏移量
    CancellationToken ct = default)
```

**参数**：
- `rfidNumber` - RFID设备编号（1或2）
- `offset` - 数据偏移量（字节）
- `ct` - 取消令牌

**返回值**：
- `RfidData` - 成功读取的数据
- `null` - 读取失败

**使用示例**：
```csharp
// 读取工位三位置1的数据（RFID1，偏移142）
var rfidData = await _rfidService.ReadRfidDataAsync(1, 142, ct);
if (rfidData != null)
{
    Console.WriteLine($"工位三位置1 - 挡位号: {rfidData.GearNumber}");
}
```

### 4. 测试连接

```csharp
// 测试RFID1连接
var isConnected1 = await _rfidService.TestRfid1ConnectionAsync();

// 测试RFID2连接
var isConnected2 = await _rfidService.TestRfid2ConnectionAsync();
```

## RfidData 模型

```csharp
public class RfidData
{
    /// <summary>
    /// 挡位号（0-255）
    /// </summary>
    public byte GearNumber { get; set; }

    /// <summary>
    /// 数量（0-255）
    /// </summary>
    public byte Quantity { get; set; }

    /// <summary>
    /// 设备ID（10字符，ASCII编码）
    /// </summary>
    public string DeviceId { get; set; }

    /// <summary>
    /// 读取时间戳
    /// </summary>
    public DateTime Timestamp { get; set; }
}
```

## 配置示例

### appsettings.json

```json
{
  "Rfid1": {
    "Name": "RFID读写器1",
    "IpAddress": "192.168.1.110",
    "Port": 502,
    "SlaveId": 1,
    "Timeout": 3000
  },
  "Rfid2": {
    "Name": "RFID读写器2",
    "IpAddress": "192.168.1.111",
    "Port": 502,
    "SlaveId": 1,
    "Timeout": 3000
  }
}
```

## 使用场景

### 场景1：工位一分流控制

```csharp
// FlowControlService.cs
private async Task ProcessStation1(CancellationToken ct)
{
    // 检测PLC标志位
    var flagValue = await _wePlcService.ReadInt16Async("DB1000.0", ct);
    if (flagValue != 1) return;

    // 读取RFID1数据
    var rfidData = await _rfidService.ReadRfid1Async(ct);
    if (rfidData == null)
    {
        _logger.Warn("工位一RFID读取失败");
        return;
    }

    // 使用数据
    var gearNumber = rfidData.GearNumber;
    var quantity = rfidData.Quantity;
    var deviceId = rfidData.DeviceId;
    
    // 查询分流方向
    var direction = _mappingService.GetDirection(WorkStationType.Station1, gearNumber);
    
    // 写入控制信号
    await _wePlcService.WriteInt16Async("DB1000.8", direction == FlowDirection.Straight ? 1 : 2, ct);
}
```

### 场景2：工位三MES拦截

```csharp
// Station3Service.cs
private async Task ProcessPosition1(CancellationToken ct)
{
    // 检测PLC标志位
    var flagValue = await _wePlcService.ReadInt16Async("DB1000.48", ct);
    if (flagValue != 1) return;

    // 读取RFID数据（工位三位置1，偏移142）
    var rfidData = await _rfidService.ReadRfidDataAsync(1, 142, ct);
    if (rfidData == null)
    {
        _logger.Warn("工位三位置1 RFID读取失败");
        return;
    }

    // 查询分流方向
    var direction = _mappingService.GetDirection(WorkStationType.Station3, rfidData.GearNumber);
    
    if (direction == FlowDirection.Side)
    {
        // 调用MES拦截接口
        var needIntercept = await _mesInterceptionService.CheckInterceptionAsync(
            rfidData.GearNumber,
            rfidData.DeviceId,
            rfidData.Quantity,
            "工位三位置1",
            ct);
        
        // 根据MES返回决定控制信号
        var signal = needIntercept ? 2 : 1; // 2=侧流，1=直流
        await _wePlcService.WriteInt16Async("DB1000.56", signal, ct);
    }
}
```

## 错误处理

### 常见错误

1. **连接失败**
   - 检查网络连接
   - 检查IP地址和端口
   - 检查RFID设备是否开机

2. **读取超时**
   - 增加Timeout配置
   - 检查网络延迟
   - 检查RFID设备响应

3. **数据解析失败**
   - 检查数据偏移量是否正确
   - 检查RFID设备数据格式
   - 查看日志了解详细错误

### 错误日志示例

```
[ERROR] RFID1连接失败: Connection refused
[ERROR] RFID1读取失败: Timeout waiting for response
[WARN] RFID数据长度不足: 60, 需要至少 80
[ERROR] 解析RFID数据异常: Index out of range
```

## 性能优化

### 1. 连接复用
服务自动管理连接，无需每次读取都重新连接。

### 2. 超时设置
合理设置超时时间，避免长时间等待：
```json
{
  "Rfid1": {
    "Timeout": 3000  // 3秒超时
  }
}
```

### 3. 异步读取
所有读取操作都是异步的，不会阻塞主线程。

## 调试技巧

### 1. 启用详细日志

```csharp
_logger.Debug($"RFID1读取原始数据: {BitConverter.ToString(dataBytes)}");
```

### 2. 测试连接

```csharp
var isConnected = await _rfidService.TestRfid1ConnectionAsync();
if (!isConnected)
{
    Console.WriteLine("RFID1连接失败，请检查配置");
}
```

### 3. 手动读取测试

```csharp
// 直接读取原始数据
var client = new ModbusTcpNet("192.168.1.110", 502, 1);
var result = await client.ReadAsync("0", 40);
if (result.IsSuccess)
{
    Console.WriteLine($"读取成功: {BitConverter.ToString(result.Content)}");
}
```

## 注意事项

1. **数据偏移**：不同工位的数据偏移不同，使用时要注意
2. **设备ID**：设备ID是ASCII编码，可能包含空字符，需要Trim处理
3. **挡位号0**：挡位号为0表示RFID读取异常，需要特殊处理
4. **并发读取**：避免同时读取同一个RFID设备，可能导致数据混乱

## 相关文档

- `业务服务说明.md` - 业务服务详细文档
- `README_PLC抽象层说明.md` - PLC抽象层文档
- `appsettings.example.json` - 配置文件示例

## 更新日期

2024-12-09

## 状态

✅ 已完成并测试通过
