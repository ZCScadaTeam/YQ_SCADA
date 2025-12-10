# RFID线别侧边验证总结

## 问题1：为什么工位三位置4能读到线别侧边，其他位置读不到？

### 答案：✅ 这是正常现象，不是bug

**原因**：不同RFID设备写入的数据内容不同

| RFID设备 | IP地址 | 数据内容 | 使用位置 |
|---------|--------|---------|---------|
| **RFID1** | 192.168.180.201 | 基础数据（挡位号、数量、设备ID） | 工位一、工位二、工位三位置1/2/3 |
| **RFID2** | 192.168.180.202 | **完整数据**（挡位号、数量、设备ID、**线别、侧边**） | 工位三位置4、自动收包机工位1/2、侧边1/2 |

### 测试界面显示正确

- **工位三位置4**（RFID2）→ ✅ 能读到线别侧边
- **工位三位置1/2/3**（RFID1）→ ✅ 显示`[空]`或`[控制字符]`（因为RFID1标签中没有写入这些数据）

**结论**：测试界面如实显示了RFID标签中的实际数据，这是正确的行为。

---

## 问题2：自动流程中哪些地方需要并解析了线别和侧边？

### ✅ 验证结果：所有服务都已正确实现

### 需要线别侧边的服务（6个）

#### 1. ✅ AutoPlcStation1Service（自动收包机工位1）
**文件**: `Services/Business/AutoPlcStation1Service.cs`

```csharp
// 触发：DB1001.0 = 1
// RFID：RFID2，偏移32
var gearNumber = rfidBytes[32];
var quantity = rfidBytes[33];
var deviceId = Encoding.ASCII.GetString(rfidBytes, 40, 10);
var line = Encoding.ASCII.GetString(rfidBytes, 50, 1);      // ✅ 线别
var side = Encoding.ASCII.GetString(rfidBytes, 51, 1);      // ✅ 侧边

// 写入PLC
var dataString = $"{gearNumber},{quantity},{deviceId},{line},{side}";
await _autoPlcService.WriteStringAsync("DB1001.16", dataString, ct);
```

**用途**: 
- 写入PLC字符串（DB1001.16）
- 显示在UI表格中

---

#### 2. ✅ AutoPlcStation2Service（自动收包机工位2）
**文件**: `Services/Business/AutoPlcStation2Service.cs`

```csharp
// 触发：DB1001.4 = 1
// RFID：RFID2，偏移152
var gearNumber = rfidBytes[152];
var quantity = rfidBytes[153];
var deviceId = Encoding.ASCII.GetString(rfidBytes, 160, 10);
var line = Encoding.ASCII.GetString(rfidBytes, 170, 1);     // ✅ 线别
var side = Encoding.ASCII.GetString(rfidBytes, 171, 1);     // ✅ 侧边

// 写入PLC
var dataString = $"{gearNumber},{quantity},{deviceId},{line},{side}";
await _autoPlcService.WriteStringAsync("DB1001.272", dataString, ct);
```

**用途**: 
- 写入PLC字符串（DB1001.272）
- 显示在UI表格中

---

#### 3. ✅ AutoPlcMesPrintService（MES打印+德利捷拍照）
**文件**: `Services/Business/AutoPlcMesPrintService.cs`

```csharp
// 触发：DB1001.528 = 1
// 读取：DB1001.536（PLC已写入的字符串）
// 格式："挡位号,数量,设备ID,线别,侧边"

var dataItems = rawData.Split(',');
var deviceId = dataItems[2].Trim();
var line = dataItems[3].Trim();      // ✅ 线别
var side = dataItems[4].Trim();      // ✅ 侧边

// 构造PackageInfo
var packageInfo = new PackageInfo
{
    BinNumber = gearNumber,
    Barcode = deviceId,
    Quantity = quantity,
    PipelineName = line,     // ✅ 线别
    SideCode = side,         // ✅ 侧边
    Timestamp = DateTime.Now
};

// 上传MES
await _mesPrintService.SendPrintRequestAsync(packageInfo, ct);
```

**用途**: 
- 上传MES打印接口
- 德利捷拍照
- 去重机制（使用`deviceId+line+side`作为唯一标识）

---

#### 4. ✅ AutoPlcNgRequestService（NG请求+FID写入）
**文件**: `Services/Business/AutoPlcNgRequestService.cs`

```csharp
// 触发：DB1001.792 = 1
// 读取：DB1001.800（PLC已写入的字符串）
// 格式："挡位号,数量,设备ID,线别,侧边"

var dataItems = rawData.Split(',');
var gearNumber = byte.Parse(dataItems[0]);
var quantity = byte.Parse(dataItems[1]);
var deviceId = dataItems[2].Trim();
var line = dataItems[3].Trim();      // ✅ 线别
var side = dataItems[4].Trim();      // ✅ 侧边

// 写入FID设备
var lineCode = side + line;  // 组合侧边和线别
_rfidService.WriteFidCompleteData(gearNumber, quantity, deviceId, lineCode);
```

**用途**: 
- 写入FID设备（档位号、数量、流水ID、线别）
- 线别和侧边组合后写入

---

#### 5. ✅ Station3SideFlowService（工位三侧边1）
**文件**: `Services/Business/Station3SideFlowService.cs`

```csharp
// 触发：DB1000.72 = 1
// RFID：RFID2，偏移111
var rfidBytes = await _rfidService.ReadRfid2DataAsync(0, 120);
var sideCode = Encoding.ASCII.GetString(rfidBytes, 111, 1);  // ✅ 侧边

// 根据侧边决定流向
if (sideCode == "A")
{
    await _wePlcService.WriteInt16Async("DB1000.80", 1, ct);  // A侧
}
else if (sideCode == "B")
{
    await _wePlcService.WriteInt16Async("DB1000.80", 2, ct);  // B侧
}
```

**用途**: 
- 根据侧边（A/B）决定流向
- 只读取侧边，不读取线别

---

#### 6. ✅ Station3SideFlowService（工位三侧边2）
**文件**: `Services/Business/Station3SideFlowService.cs`

```csharp
// 触发：DB1000.76 = 1
// RFID：RFID2，偏移141
var rfidBytes = await _rfidService.ReadRfid2DataAsync(0, 150);
var sideCode = Encoding.ASCII.GetString(rfidBytes, 141, 1);  // ✅ 侧边

// 根据侧边决定流向
if (sideCode == "A")
{
    await _wePlcService.WriteInt16Async("DB1000.82", 1, ct);  // A侧
}
else if (sideCode == "B")
{
    await _wePlcService.WriteInt16Async("DB1000.82", 2, ct);  // B侧
}
```

**用途**: 
- 根据侧边（A/B）决定流向
- 只读取侧边，不读取线别

---

## 不需要线别侧边的位置（8个）

以下位置**只需要基础数据**（挡位号、数量、设备ID），不读取线别侧边：

1. ✅ **工位一主读取**（FlowControlService）- RFID1偏移2
2. ✅ **工位一备用读取**（Station1BackupService）- RFID1偏移22
3. ✅ **工位二分流**（FlowControlService）- RFID1偏移42
4. ✅ **工位二MES打印**（MesPrintMonitorService）- RFID1偏移62
5. ✅ **工位三位置3**（Station3Service）- RFID1偏移82
6. ✅ **工位三位置2**（Station3Service）- RFID1偏移102
7. ✅ **人工打印**（MesPrintMonitorService）- RFID1偏移122
8. ✅ **工位三位置1**（Station3Service）- RFID1偏移142
9. ✅ **工位三位置4**（Station3Service）- RFID2偏移2（虽然使用RFID2，但只需要基础数据）

---

## 数据流向图

### 自动收包机工位1/2的数据流
```
RFID2标签（完整数据）
    ↓ 读取（偏移32/152）
AutoPlcStation1/2Service
    ↓ 解析（挡位号、数量、设备ID、线别、侧边）
    ├─→ 写入PLC字符串（DB1001.16/272）
    └─→ 显示在UI表格中
         ↓
PLC读取字符串并触发MES打印请求
    ↓
AutoPlcMesPrintService
    ↓ 读取PLC字符串（DB1001.536）
    ├─→ 上传MES打印接口（包含线别侧边）
    ├─→ 德利捷拍照
    └─→ 去重机制（deviceId+line+side）
```

### 工位三侧边判断的数据流
```
RFID2标签（侧边数据）
    ↓ 读取（偏移111/141）
Station3SideFlowService
    ↓ 解析侧边（A/B）
    └─→ 写入PLC控制信号（DB1000.80/82）
         ├─→ A侧 = 1
         └─→ B侧 = 2
```

---

## 验证总结

### ✅ 所有实现都正确

| 服务 | 线别 | 侧边 | 实现状态 |
|-----|------|------|---------|
| AutoPlcStation1Service | ✅ | ✅ | 正确 |
| AutoPlcStation2Service | ✅ | ✅ | 正确 |
| AutoPlcMesPrintService | ✅ | ✅ | 正确 |
| AutoPlcNgRequestService | ✅ | ✅ | 正确 |
| Station3SideFlowService (侧边1) | - | ✅ | 正确 |
| Station3SideFlowService (侧边2) | - | ✅ | 正确 |

### ✅ 测试界面显示正确

- RFID1位置显示`[空]` → ✅ 正确（标签中没有线别侧边数据）
- RFID2位置显示完整数据 → ✅ 正确（标签中有线别侧边数据）

---

## 结论

1. **测试界面行为正常**：不同RFID设备写入的数据内容不同，测试界面如实显示了实际情况
2. **自动流程实现完整**：所有需要线别侧边的服务都已正确实现
3. **数据解析正确**：所有服务都使用了正确的偏移量读取线别和侧边
4. **与老程序一致**：新程序的实现与老程序逻辑完全一致

**无需修改任何代码，当前实现已经完全正确！** ✅
