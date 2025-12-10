# RFID连接与读取位置说明

## 一、RFID连接配置

程序中共有 **2个RFID连接**：

### 1. RFID1（RFID读写器1）
- **IP地址**：`192.168.180.204`
- **端口**：`502`
- **协议**：Modbus TCP
- **从站ID**：`1`
- **超时时间**：3000ms

### 2. RFID2（RFID读写器2）
- **IP地址**：`192.168.180.202`
- **端口**：`502`
- **协议**：Modbus TCP
- **从站ID**：`1`
- **超时时间**：3000ms

**配置文件位置**：`Assets/Configs/AutoPackageConfig.json`

## 二、RFID服务实现

**服务类**：`RfidService.cs`
**位置**：`Services/Communication/RfidService.cs`

### 核心方法

```csharp
// 读取RFID1数据
public async Task<byte[]> ReadRfid1DataAsync(int startAddress, int length)

// 读取RFID2数据
public async Task<byte[]> ReadRfid2DataAsync(int startAddress, int length)

// 从RFID1读取包裹信息
public async Task<PackageInfo> ReadPackageInfoFromRfid1Async(int offset)

// 从RFID2读取包裹信息
public async Task<PackageInfo> ReadPackageInfoFromRfid2Async(int offset)

// 写入RFID1数据
public async Task<bool> WriteRfid1DataAsync(int startAddress, byte[] data)
```

## 三、RFID读取位置详细说明

### 位置1：工位一（FlowControlService）

**服务类**：`FlowControlService.cs`
**方法**：`ProcessStation1()`
**使用的RFID**：**RFID1**

```csharp
// 读取RFID1数据（工位一数据从偏移2开始，读取80字节）
var rfidBytes = await _rfidService.ReadRfid1DataAsync(0, 80);

// 解析RFID数据（偏移2）
var gearNumber = rfidBytes[2];      // 挡位号
var quantity = rfidBytes[3];        // 数量
var deviceId = System.Text.Encoding.ASCII.GetString(rfidBytes, 10, 10); // 设备ID
```

**数据结构**：
- **寄存器起始地址**：0
- **字节偏移**：2
- **挡位号位置**：字节偏移2（寄存器1高字节）
- **数量位置**：字节偏移3（寄存器1低字节）
- **设备ID位置**：字节偏移10-19（寄存器5-9）

**触发条件**：WePLC的 `DB1000.0 = 1`

---

### 位置2：工位二（FlowControlService）

**服务类**：`FlowControlService.cs`
**方法**：`ProcessStation2()`
**使用的RFID**：**RFID2**

```csharp
// 读取RFID2数据（工位二数据从偏移42开始，读取80字节）
var rfidBytes = await _rfidService.ReadRfid2DataAsync(0, 80);

// 解析RFID数据（偏移42）
var gearNumber = rfidBytes[42];     // 挡位号
var quantity = rfidBytes[43];       // 数量
var deviceId = System.Text.Encoding.ASCII.GetString(rfidBytes, 50, 10); // 设备ID
```

**数据结构**：
- **寄存器起始地址**：0
- **字节偏移**：42
- **挡位号位置**：字节偏移42（寄存器21高字节）
- **数量位置**：字节偏移43（寄存器21低字节）
- **设备ID位置**：字节偏移50-59（寄存器25-29）

**触发条件**：WePLC的 `DB1000.24 = 1`

---

### 位置3：工位三位置1（Station3Service）

**服务类**：`Station3Service.cs`
**方法**：`ProcessPosition1()` → `ProcessStation3Position()`
**使用的RFID**：**RFID1**

```csharp
// 读取RFID1数据（根据offset读取不同位置）
var rfidBytes = await _rfidService.ReadRfid1DataAsync(0, offset + 20);

// 解析RFID数据（offset=142）
var gearNumber = rfidBytes[142];    // 挡位号
var quantity = rfidBytes[143];      // 数量
var deviceId = System.Text.Encoding.ASCII.GetString(rfidBytes, 150, 10); // 设备ID
```

**数据结构**：
- **寄存器起始地址**：0
- **字节偏移**：142
- **挡位号位置**：字节偏移142（寄存器71高字节）
- **数量位置**：字节偏移143（寄存器71低字节）
- **设备ID位置**：字节偏移150-159（寄存器75-79）

**触发条件**：WePLC的 `DB1000.48 = 1`

---

### 位置4：工位三位置2（Station3Service）

**服务类**：`Station3Service.cs`
**方法**：`ProcessPosition2()` → `ProcessStation3Position()`
**使用的RFID**：**RFID1**

```csharp
// 读取RFID1数据（offset=102）
var rfidBytes = await _rfidService.ReadRfid1DataAsync(0, offset + 20);

// 解析RFID数据（offset=102）
var gearNumber = rfidBytes[102];    // 挡位号
var quantity = rfidBytes[103];      // 数量
var deviceId = System.Text.Encoding.ASCII.GetString(rfidBytes, 110, 10); // 设备ID
```

**数据结构**：
- **寄存器起始地址**：0
- **字节偏移**：102
- **挡位号位置**：字节偏移102（寄存器51高字节）
- **数量位置**：字节偏移103（寄存器51低字节）
- **设备ID位置**：字节偏移110-119（寄存器55-59）

**触发条件**：WePLC的 `DB1000.50 = 1`

---

### 位置5：工位三位置3（Station3Service）

**服务类**：`Station3Service.cs`
**方法**：`ProcessPosition3()` → `ProcessStation3Position()`
**使用的RFID**：**RFID1**

```csharp
// 读取RFID1数据（offset=62）
var rfidBytes = await _rfidService.ReadRfid1DataAsync(0, offset + 20);

// 解析RFID数据（offset=62）
var gearNumber = rfidBytes[62];     // 挡位号
var quantity = rfidBytes[63];       // 数量
var deviceId = System.Text.Encoding.ASCII.GetString(rfidBytes, 70, 10); // 设备ID
```

**数据结构**：
- **寄存器起始地址**：0
- **字节偏移**：62
- **挡位号位置**：字节偏移62（寄存器31高字节）
- **数量位置**：字节偏移63（寄存器31低字节）
- **设备ID位置**：字节偏移70-79（寄存器35-39）

**触发条件**：WePLC的 `DB1000.52 = 1`

---

### 位置6：工位三位置4（Station3Service）

**服务类**：`Station3Service.cs`
**方法**：`ProcessPosition4()` → `ProcessStation3Position()`
**使用的RFID**：**RFID1**

```csharp
// 读取RFID1数据（offset=22）
var rfidBytes = await _rfidService.ReadRfid1DataAsync(0, offset + 20);

// 解析RFID数据（offset=22）
var gearNumber = rfidBytes[22];     // 挡位号
var quantity = rfidBytes[23];       // 数量
var deviceId = System.Text.Encoding.ASCII.GetString(rfidBytes, 30, 10); // 设备ID
```

**数据结构**：
- **寄存器起始地址**：0
- **字节偏移**：22
- **挡位号位置**：字节偏移22（寄存器11高字节）
- **数量位置**：字节偏移23（寄存器11低字节）
- **设备ID位置**：字节偏移30-39（寄存器15-19）

**触发条件**：WePLC的 `DB1000.54 = 1`

---

## 四、RFID使用总结

### RFID1的使用位置（共5个）

| 位置 | 工位 | 字节偏移 | 寄存器地址 | 触发条件 | 服务类 |
|------|------|---------|-----------|---------|--------|
| 1 | 工位一 | 2 | 1 | DB1000.0=1 | FlowControlService |
| 2 | 工位三位置4 | 22 | 11 | DB1000.54=1 | Station3Service |
| 3 | 工位三位置3 | 62 | 31 | DB1000.52=1 | Station3Service |
| 4 | 工位三位置2 | 102 | 51 | DB1000.50=1 | Station3Service |
| 5 | 工位三位置1 | 142 | 71 | DB1000.48=1 | Station3Service |

### RFID2的使用位置（共1个）

| 位置 | 工位 | 字节偏移 | 寄存器地址 | 触发条件 | 服务类 |
|------|------|---------|-----------|---------|--------|
| 1 | 工位二 | 42 | 21 | DB1000.24=1 | FlowControlService |

### 关键发现

1. **RFID1负责5个位置**：工位一 + 工位三的4个位置
2. **RFID2负责1个位置**：工位二
3. **所有位置的数据结构相同**：
   - 挡位号：偏移+0（1字节）
   - 数量：偏移+1（1字节）
   - 保留：偏移+2到偏移+7（6字节）
   - 设备ID：偏移+8到偏移+17（10字节）

## 五、测试模拟器配置

### 本地测试配置

**配置文件**：`Assets/Configs/AutoPackageConfig.LocalTest.json`

```json
"Rfid1": {
  "IpAddress": "127.0.0.1",
  "Port": 10502
},
"Rfid2": {
  "IpAddress": "127.0.0.1",
  "Port": 10503
}
```

### 启动模拟器

```bash
# 启动RFID1模拟器（端口10502）
python TestSimulators/RFIDSimulator/rfid_simulator_advanced.py --port 10502

# 启动RFID2模拟器（端口10503）
python TestSimulators/RFIDSimulator/rfid_simulator_advanced.py --port 10503
```

## 六、数据写入快速参考

### 工位一（RFID1，寄存器1）

```python
# 挡位5，数量100
write_register(1, 1380)  # (5 << 8) | 100
```

### 工位二（RFID2，寄存器21）

```python
# 挡位8，数量150
write_register(21, 2198)  # (8 << 8) | 150
```

### 工位三位置1（RFID1，寄存器71）

```python
# 挡位12，数量200
write_register(71, 3272)  # (12 << 8) | 200
```

### 工位三位置2（RFID1，寄存器51）

```python
# 挡位6，数量120
write_register(51, 1656)  # (6 << 8) | 120
```

### 工位三位置3（RFID1，寄存器31）

```python
# 挡位9，数量80
write_register(31, 2384)  # (9 << 8) | 80
```

### 工位三位置4（RFID1，寄存器11）

```python
# 挡位3，数量90
write_register(11, 858)  # (3 << 8) | 90
```

## 七、相关文档

- [RFID读取逻辑对比分析](TestSimulators/RFIDSimulator/RFID读取逻辑对比分析.md)
- [HSL工具快速测试指南](TestSimulators/RFIDSimulator/HSL工具快速测试指南.md)
- [工位三位置1测试数据写入指南](TestSimulators/RFIDSimulator/工位三位置1测试数据写入指南.md)
- [Modbus TCP 16进制数据格式](TestSimulators/RFIDSimulator/Modbus_TCP_16进制数据格式.md)
