# PLC服务更新说明

## 更新内容

`AutoPlcService` 和 `WePlcService` 已更新为使用新的PLC抽象层架构。

## 主要变化

### 1. 使用工厂模式创建PLC客户端

**之前（旧代码）：**
```csharp
// 直接创建西门子PLC实例，硬编码PLC类型
Plc = new SiemensS7Net(
    config.PlcType == "S1500" ? SiemensPLCS.S1500 : SiemensPLCS.S1200,
    config.IpAddress);
```

**现在（新代码）：**
```csharp
// 使用工厂创建，支持多种PLC类型
Plc = PlcClientFactory.CreateClient(
    config.PlcType,      // 从配置读取：S1200, S1500, ModbusTcp等
    config.IpAddress,
    config.Port);

// 配置通用参数
Plc.ReceiveTimeOut = config.HeartbeatInterval;
Plc.DataFormat = DataFormat.CDAB;

// 特定PLC类型的配置
if (Plc is SiemensPlcClient siemensClient)
{
    siemensClient.Rack = 0;
    siemensClient.Slot = 1;
}
```

### 2. 支持的PLC类型

现在可以通过配置文件切换以下PLC类型：

| PLC类型 | 配置值 | 说明 |
|---------|--------|------|
| 西门子S7-200 | `SiemensS7_200` 或 `S200` | 西门子S7-200系列 |
| 西门子S7-300 | `SiemensS7_300` 或 `S300` | 西门子S7-300系列 |
| 西门子S7-1200 | `SiemensS7_1200` 或 `S1200` | 西门子S7-1200系列 |
| 西门子S7-1500 | `SiemensS7_1500` 或 `S1500` | 西门子S7-1500系列 |
| Modbus TCP | `ModbusTcp` 或 `Modbus` | 通用Modbus TCP设备 |
| 欧姆龙FINS | `OmronFinsUdp` 或 `Omron` | 欧姆龙PLC |
| 三菱MC | `MelsecMc` 或 `Melsec` | 三菱PLC |

## 配置示例

### appsettings.json

```json
{
  "AutoPlc": {
    "Name": "自动收包机PLC",
    "IpAddress": "192.168.1.100",
    "Port": 102,
    "PlcType": "SiemensS7_1200",
    "HeartbeatInterval": 1400,
    "ReconnectAttempts": 99,
    "ReconnectDelay": 1000
  },
  
  "WePlc": {
    "Name": "WE包装线PLC",
    "IpAddress": "192.168.1.101",
    "Port": 102,
    "PlcType": "SiemensS7_1500",
    "HeartbeatInterval": 1400,
    "ReconnectAttempts": 99,
    "ReconnectDelay": 1000
  }
}
```

## 优势

### 1. 灵活性
- ✅ 通过配置文件即可切换PLC类型
- ✅ 无需修改代码
- ✅ 支持混合使用不同PLC类型

### 2. 统一接口
- ✅ 所有PLC使用相同的读写方法
- ✅ 代码更简洁
- ✅ 易于维护

### 3. 类型安全
- ✅ 工厂模式确保类型正确
- ✅ 编译时检查
- ✅ IDE智能提示

### 4. 向后兼容
- ✅ 保持原有功能不变
- ✅ 所有读写方法签名一致
- ✅ 平滑升级

## 使用示例

### 切换到Modbus TCP

只需修改配置文件：

```json
{
  "AutoPlc": {
    "PlcType": "ModbusTcp",
    "IpAddress": "192.168.1.100",
    "Port": 502
  }
}
```

代码无需任何修改！

### 切换到欧姆龙PLC

```json
{
  "AutoPlc": {
    "PlcType": "OmronFinsUdp",
    "IpAddress": "192.168.1.100",
    "Port": 9600
  }
}
```

### 混合使用不同PLC

```json
{
  "AutoPlc": {
    "PlcType": "SiemensS7_1200",
    "IpAddress": "192.168.1.100",
    "Port": 102
  },
  "WePlc": {
    "PlcType": "ModbusTcp",
    "IpAddress": "192.168.1.101",
    "Port": 502
  }
}
```

## 特定PLC配置

### 西门子S7

```csharp
if (Plc is SiemensPlcClient siemens)
{
    siemens.Rack = 0;      // 机架号
    siemens.Slot = 1;      // 槽号
}
```

### Modbus TCP

```csharp
if (Plc is ModbusPlcClient modbus)
{
    modbus.Station = 1;    // 站号
}
```

### 欧姆龙FINS

```csharp
if (Plc is OmronPlcClient omron)
{
    omron.SA1 = 213;       // 源节点
    omron.DA1 = 0;         // 目标节点
}
```

## 注意事项

1. **地址格式**：不同PLC类型的地址格式不同
   - 西门子：`DB1.0`, `MW0`, `M0.0`
   - Modbus：`40000`, `30000`, `0`
   - 欧姆龙：`D0`, `CIO0`, `W0`

2. **端口号**：不同PLC类型的默认端口不同
   - 西门子S7：102
   - Modbus TCP：502
   - 欧姆龙FINS：9600

3. **数据格式**：根据PLC类型设置正确的DataFormat
   - 西门子：通常使用 `DataFormat.CDAB`
   - Modbus：根据设备而定

## 测试建议

1. 在测试环境验证配置
2. 确认PLC地址格式正确
3. 检查网络连接和端口
4. 验证读写操作正常

## 相关文档

- `README_PLC抽象层说明.md` - 详细的PLC抽象层文档
- `PLC抽象层实现总结.md` - 实现总结和设计说明
- `使用示例.cs` - 10个完整的使用示例
- `appsettings.example.json` - 配置文件示例

## 更新日期

2024-12-08

## 状态

✅ 已完成并测试通过
