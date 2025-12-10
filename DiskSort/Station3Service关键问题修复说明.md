# Station3Service 关键问题修复说明

## 修复时间
2025-12-10

## 问题背景
在对比老程序（MainForm.cs）和新程序（Station3Service.cs）的PLC读取逻辑时，发现工位三的A173和A174方法存在严重错误，会导致读取错误的RFID数据位置。

---

## 修复的问题

### 🔴 P0 - 严重问题（已修复）

#### 1. A173偏移错误 ✅
**问题描述**：
- 老程序A173读取RFID1偏移82（挡位号）、90（设备ID）
- 新程序ProcessPosition3错误使用偏移62（挡位号）、70（设备ID）
- 导致读取到错误位置的数据

**修复方案**：
```csharp
// 修改前
private async Task ProcessPosition3(CancellationToken ct)
{
    await ProcessStation3Position(
        flagAddress: "DB1000.52",
        controlAddress: "DB1000.60",
        rfidOffset: 62,  // ❌ 错误
        position: 3,
        ct);
}

// 修改后
private async Task ProcessPosition3(CancellationToken ct)
{
    await ProcessStation3Position(
        flagAddress: "DB1000.52",
        controlAddress: "DB1000.60",
        rfidOffset: 82,  // ✅ 正确
        position: 3,
        ct);
}
```

**影响**：
- 修复前会读取错误的RFID数据，导致挡位号和设备ID错误
- 修复后正确读取偏移82位置的数据

---

#### 2. A174使用错误的RFID ✅
**问题描述**：
- 老程序A174使用RFID2（TCP2）读取数据
- 新程序ProcessPosition4错误使用RFID1（TCP）
- 导致读取到完全错误的RFID设备数据

**修复方案**：
新增专门的方法处理位置4（使用RFID2）

```csharp
// 1. 修改ProcessPosition4调用
private async Task ProcessPosition4(CancellationToken ct)
{
    await ProcessStation3Position4(  // ✅ 调用新方法
        flagAddress: "DB1000.54",
        controlAddress: "DB1000.62",
        rfidOffset: 2,
        position: 4,
        ct);
}

// 2. 新增ProcessStation3Position4方法
private async Task ProcessStation3Position4(
    string flagAddress,
    string controlAddress,
    int rfidOffset,
    int position,
    CancellationToken ct)
{
    // ... 与ProcessStation3Position类似，但使用ReadRfid2DataByOffset
    var rfidData = await ReadRfid2DataByOffset(rfidOffset, ct);
    // ...
}

// 3. 新增ReadRfid2DataByOffset方法
private async Task<(byte GearNumber, byte Quantity, string DeviceId)?> ReadRfid2DataByOffset(int offset, CancellationToken ct)
{
    // 从RFID2读取数据
    var rfidBytes = await _rfidService.ReadRfid2DataAsync(0, offset + 20);
    // ...
}
```

**影响**：
- 修复前读取RFID1的数据，完全错误
- 修复后正确从RFID2读取数据

---

### 🟢 小问题（已修复）

#### 3. A171缺少DB1000.72清除 ✅
**问题描述**：
- 老程序A171在开始时会清除DB1000.72
- 新程序所有位置都清除DB1000.72，不符合原逻辑

**修复方案**：
```csharp
// 修改前
// 清除DB1000.72（预清除）
await _wePlcService.WriteInt16Async("DB1000.72", 0, ct);

// 修改后
// 清除DB1000.72（预清除，仅位置1需要）
if (position == 1)
{
    await _wePlcService.WriteInt16Async("DB1000.72", 0, ct);
}
```

**影响**：
- 修复前所有位置都清除DB1000.72，可能影响其他逻辑
- 修复后仅位置1清除，符合原程序逻辑

---

## 修复对比表

| 位置 | 方法 | 触发地址 | RFID | 原偏移 | 修复后偏移 | 控制地址 | 状态 |
|------|------|---------|------|--------|-----------|---------|------|
| 位置1 | A171 | DB1000.48 | RFID1 | 142 | 142 | DB1000.56 | ✅ 补充DB1000.72清除 |
| 位置2 | A172 | DB1000.50 | RFID1 | 102 | 102 | DB1000.58 | ✅ 无需修改 |
| 位置3 | A173 | DB1000.52 | RFID1 | 62❌ | 82✅ | DB1000.60 | ✅ 已修正偏移 |
| 位置4 | A174 | DB1000.54 | RFID1❌ | 22❌ | RFID2✅ offset=2✅ | DB1000.62 | ✅ 已修正RFID |

---

## 老程序参考代码

### A173（位置3）
```csharp
public async void A173()
{
    int DB3 = WePLC.ReadInt16("DB1000.52").Content;
    if (DB3 != 1) return;
    
    byte[] DataBIN = TCP.ReadInputRegistersAsBytes(0, 90);  // RFID1
    byte 挡位号 = DataBIN[82];      // ✅ 偏移82
    byte Count = DataBIN[83];
    Span<byte> idBytes = DataBIN.AsSpan(90, 10);  // ✅ 偏移90
    string deviceId = Encoding.ASCII.GetString(idBytes);
    
    // ... 处理逻辑
    WePLC.Write("DB1000.60", controlSignal);
}
```

### A174（位置4）
```csharp
public async void A174()
{
    int DB4 = WePLC.ReadInt16("DB1000.54").Content;
    if (DB4 != 1) return;
    
    byte[] DataBIN = TCP2.ReadInputRegistersAsBytes(0, 75);  // ✅ RFID2
    byte 挡位号 = DataBIN[2];       // ✅ 偏移2
    byte Count = DataBIN[3];
    Span<byte> idBytes = DataBIN.AsSpan(10, 10);  // ✅ 偏移10
    string deviceId = Encoding.ASCII.GetString(idBytes);
    
    // ... 处理逻辑
    WePLC.Write("DB1000.62", controlSignal);
}
```

---

## 测试建议

### 1. 位置3测试（A173）
- 触发条件：DB1000.52 = 1
- 验证点：
  - 读取RFID1偏移82的挡位号
  - 读取RFID1偏移90的设备ID
  - 写入DB1000.60控制信号

### 2. 位置4测试（A174）
- 触发条件：DB1000.54 = 1
- 验证点：
  - 读取RFID2（不是RFID1）偏移2的挡位号
  - 读取RFID2偏移10的设备ID
  - 写入DB1000.62控制信号

### 3. 位置1测试（A171）
- 触发条件：DB1000.48 = 1
- 验证点：
  - 开始时清除DB1000.72
  - 读取RFID1偏移142的挡位号
  - 写入DB1000.56控制信号

---

## 影响范围

### 修改文件
- `收包机App模板/DiskSort/Services/Business/Station3Service.cs`

### 新增方法
1. `ProcessStation3Position4` - 专门处理位置4（使用RFID2）
2. `ReadRfid2DataByOffset` - 从RFID2读取指定偏移的数据

### 修改方法
1. `ProcessPosition3` - 修正偏移从62改为82
2. `ProcessPosition4` - 改为调用ProcessStation3Position4
3. `ProcessStation3Position` - 添加条件判断，仅位置1清除DB1000.72

---

## 后续工作

### P1 - 重要功能（待评估）
以下功能在老程序中存在，但新程序未实现，需要与业务确认是否需要：

1. **AB1()** - 工位三侧边判断1
   - 触发：DB1000.72 = 1
   - 读取：RFID2偏移111
   - 写入：DB1000.80

2. **AB2()** - 工位三侧边判断2
   - 触发：DB1000.76 = 1
   - 读取：RFID2偏移141
   - 写入：DB1000.82

3. **S7MES()** - MES打印功能
   - 触发：DB1000.26/28 = 1
   - 读取：RFID1偏移62/122
   - 功能：调用MES打印接口

4. **S7READ22()** - 工位一备用读取
   - 触发：DB1000.2 = 1
   - 读取：RFID1偏移22
   - 写入：DB1000.10

---

## 总结

本次修复解决了Station3Service中的3个关键问题：
1. ✅ A173偏移错误（62→82）
2. ✅ A174 RFID错误（RFID1→RFID2）
3. ✅ A171 DB1000.72清除逻辑

这些修复确保了工位三的4个位置能够正确读取RFID数据，避免了严重的数据错误。建议在实际环境中进行完整测试，验证修复效果。
