# RFID线别侧边数据分析

## 问题1：为什么工位三位置4能读到线别侧边，其他位置读不到？

### 答案：与使用的RFID设备有关

**关键发现**：
- **工位三位置4** 使用 **RFID2**（TCP2）
- **工位三位置1/2/3** 使用 **RFID1**（TCP）

### 老程序证据

#### 工位三位置4（A174方法）- 使用RFID2
```csharp
byte[] DataBIN = TCP2.ReadInputRegistersAsBytes(0, 75);  // 使用TCP2（RFID2）
byte 挡位号 = DataBIN[2];
byte Count = DataBIN[3];
Span<byte> idBytes = DataBIN.AsSpan(10, 10);
string deviceId = Encoding.ASCII.GetString(idBytes);
// 注意：这里没有读取线别和侧边，但数据在RFID2中存在
```

#### 工位三位置1/2/3 - 使用RFID1
```csharp
byte[] DataBIN = TCP.ReadInputRegistersAsBytes(0, 90);  // 使用TCP（RFID1）
byte 挡位号 = DataBIN[偏移];
byte 数量 = DataBIN[偏移+1];
// 只有基础数据，没有线别和侧边
```

### RFID设备数据内容对比

| RFID设备 | IP地址 | 数据内容 | 使用位置 |
|---------|--------|---------|---------|
| RFID1 (TCP) | 192.168.180.201 | 基础数据（挡位号、数量、设备ID） | 工位一、工位二、工位三位置1/2/3 |
| RFID2 (TCP2) | 192.168.180.202 | **完整数据**（挡位号、数量、设备ID、**线别、侧边**） | 工位三位置4、自动收包机工位1/2、工位三侧边1/2 |

### 结论
**这不是代码问题，而是物理RFID设备写入的数据内容不同**：
- RFID1的数据标签中**没有写入线别和侧边**
- RFID2的数据标签中**写入了完整的线别和侧边**

测试界面正确显示了实际情况：
- 工位三位置4（RFID2）→ 能读到线别侧边
- 工位三位置1/2/3（RFID1）→ 显示`[空]`或`[控制字符]`

---

## 问题2：自动流程中哪些地方需要并解析了线别和侧边？

### 完整列表

#### 1. 自动收包机工位1（AutoPlcStation1Service）
**文件**: `Services/Business/AutoPlcStation1Service.cs`

```csharp
// 触发：DB1001.0 = 1
// RFID：RFID2，偏移32
// 数据：挡位号(32) + 数量(33) + 设备ID(40~49) + 线别(50) + 侧边(51)
```

**老程序对应**: `Readplc()`方法
```csharp
byte[] DataBIN = TCP2.ReadInputRegistersAsBytes(0, 90);
byte 挡位号 = DataBIN[32];
byte 数量1 = DataBIN[33];
Span<byte> idBytes = DataBIN.AsSpan(40, 10);
string ID = Encoding.ASCII.GetString(idBytes);
Span<byte> liens = DataBIN.AsSpan(50, 1);  // ✅ 读取线别
string lien = Encoding.ASCII.GetString(liens);
Span<byte> Sides = DataBIN.AsSpan(51, 1);  // ✅ 读取侧边
string Side = Encoding.ASCII.GetString(Sides);
```

**用途**: 
- 写入PLC：`DB1001.16 = "挡位号,数量,ID,线别,侧边"`
- 显示在UI表格中

---

#### 2. 自动收包机工位2（AutoPlcStation2Service）
**文件**: `Services/Business/AutoPlcStation2Service.cs`

```csharp
// 触发：DB1001.4 = 1
// RFID：RFID2，偏移152
// 数据：挡位号(152) + 数量(153) + 设备ID(160~169) + 线别(170) + 侧边(171)
```

**老程序对应**: `Readplc2()`方法
```csharp
byte[] DataBIN = TCP2.ReadInputRegistersAsBytes(0, 101);
byte 挡位号 = DataBIN[152];
byte 数量1 = DataBIN[153];
Span<byte> idBytes = DataBIN.AsSpan(160, 10);
string ID = Encoding.ASCII.GetString(idBytes);
Span<byte> liens = DataBIN.AsSpan(170, 1);  // ✅ 读取线别
string lien = Encoding.ASCII.GetString(liens);
Span<byte> Sides = DataBIN.AsSpan(171, 1);  // ✅ 读取侧边
string Side = Encoding.ASCII.GetString(Sides);
```

**用途**: 
- 写入PLC：`DB1001.272 = "挡位号,数量,ID,线别,侧边"`
- 显示在UI表格中

---

#### 3. 自动收包机MES打印（AutoPlcMesPrintService）
**文件**: `Services/Business/AutoPlcMesPrintService.cs`

```csharp
// 触发：DB1001.528 = 1
// 读取：DB1001.536（PLC已写入的字符串）
// 格式："挡位号,数量,设备ID,线别,侧边"
```

**老程序对应**: `PLC请求()`方法
```csharp
string DB3 = PLC22.ReadString("DB1001.536").Content;
// DB3格式："挡位号,数量,设备ID,线别,侧边"
await ProMES(DB3);  // 解析并上传MES
```

**用途**: 
- 上传MES打印接口
- 德利捷拍照
- 写入FID设备

---

#### 4. 自动收包机NG请求（AutoPlcNgRequestService）
**文件**: `Services/Business/AutoPlcNgRequestService.cs`

```csharp
// 触发：DB1001.792 = 1
// 读取：DB1001.800（PLC已写入的字符串）
// 格式："挡位号,数量,设备ID,线别,侧边"
```

**老程序对应**: `NG请求码()`方法
```csharp
string DB2 = PLC22.ReadString("DB1001.800").Content;
分割转换类型(DB2);  // 解析并写入FID设备
```

**用途**: 
- 写入FID设备（档位号、数量、流水ID、线别）

---

#### 5. 工位三侧边1（Station3SideFlowService）
**文件**: `Services/Business/Station3SideFlowService.cs`

```csharp
// 触发：DB1000.72 = 1
// RFID：RFID2，偏移111
// 数据：只读取侧边(111)
```

**老程序对应**: `AB1()`方法
```csharp
byte[] DataBIN = TCP2.ReadInputRegistersAsBytes(0, 95);
Span<byte> Sides = DataBIN.AsSpan(111, 1);  // ✅ 读取侧边
string Side = Encoding.ASCII.GetString(Sides);
```

**用途**: 
- 根据侧边（A/B）决定流向
- 写入PLC：`DB1000.80 = 1(A侧) 或 2(B侧)`

---

#### 6. 工位三侧边2（Station3SideFlowService）
**文件**: `Services/Business/Station3SideFlowService.cs`

```csharp
// 触发：DB1000.76 = 1
// RFID：RFID2，偏移141
// 数据：只读取侧边(141)
```

**老程序对应**: `AB2()`方法
```csharp
byte[] DataBIN = TCP2.ReadInputRegistersAsBytes(0, 95);
Span<byte> Sides = DataBIN.AsSpan(141, 1);  // ✅ 读取侧边
string Side = Encoding.ASCII.GetString(Sides);
```

**用途**: 
- 根据侧边（A/B）决定流向
- 写入PLC：`DB1000.82 = 1(A侧) 或 2(B侧)`

---

### 不需要线别侧边的位置

以下位置**不读取线别侧边**（只需要基础数据）：

1. **工位一主读取**（FlowControlService）
   - RFID1，偏移2
   - 只需要：挡位号、数量、设备ID
   - 用途：分流判断（直流/侧流）

2. **工位一备用读取**（Station1BackupService）
   - RFID1，偏移22
   - 只需要：挡位号、数量、设备ID
   - 用途：备用读取，分流判断

3. **工位二分流**（FlowControlService）
   - RFID1，偏移42
   - 只需要：挡位号、数量、设备ID
   - 用途：分流判断

4. **工位二MES打印**（MesPrintMonitorService）
   - RFID1，偏移62
   - 只需要：挡位号、数量、设备ID
   - 用途：MES打印请求

5. **工位三位置1/2/3**（Station3Service）
   - RFID1，偏移142/102/82
   - 只需要：挡位号、数量、设备ID
   - 用途：分流判断（直流/侧流/MES拦截）

6. **工位三位置4**（Station3Service）
   - RFID2，偏移2
   - 只需要：挡位号、数量、设备ID
   - 用途：分流判断
   - **注意**：虽然使用RFID2，但老程序也没有读取线别侧边

7. **人工打印**（MesPrintMonitorService）
   - RFID1，偏移122
   - 只需要：挡位号、数量、设备ID
   - 用途：人工打印请求

---

## 总结表格

### 需要线别侧边的位置（6个）

| 服务 | 触发条件 | RFID | 偏移 | 线别偏移 | 侧边偏移 | 用途 |
|-----|---------|------|------|---------|---------|------|
| AutoPlcStation1Service | DB1001.0=1 | RFID2 | 32 | 50 | 51 | 写入PLC、显示UI |
| AutoPlcStation2Service | DB1001.4=1 | RFID2 | 152 | 170 | 171 | 写入PLC、显示UI |
| AutoPlcMesPrintService | DB1001.528=1 | - | - | - | - | 从PLC读取字符串 |
| AutoPlcNgRequestService | DB1001.792=1 | - | - | - | - | 从PLC读取字符串 |
| Station3SideFlowService (侧边1) | DB1000.72=1 | RFID2 | 111 | - | 111 | 侧边分流 |
| Station3SideFlowService (侧边2) | DB1000.76=1 | RFID2 | 141 | - | 141 | 侧边分流 |

### 不需要线别侧边的位置（8个）

| 服务 | 触发条件 | RFID | 偏移 | 用途 |
|-----|---------|------|------|------|
| FlowControlService (工位一) | DB1000.0=1 | RFID1 | 2 | 分流判断 |
| Station1BackupService | DB1000.2=1 | RFID1 | 22 | 备用读取 |
| FlowControlService (工位二) | DB1000.4=1 | RFID1 | 42 | 分流判断 |
| MesPrintMonitorService (工位二) | DB1000.6=1 | RFID1 | 62 | MES打印 |
| Station3Service (位置3) | DB1000.52=1 | RFID1 | 82 | 分流判断 |
| Station3Service (位置2) | DB1000.50=1 | RFID1 | 102 | 分流判断 |
| MesPrintMonitorService (人工) | DB1000.8=1 | RFID1 | 122 | 人工打印 |
| Station3Service (位置1) | DB1000.48=1 | RFID1 | 142 | 分流判断 |
| Station3Service (位置4) | DB1000.54=1 | RFID2 | 2 | 分流判断 |

---

## 代码验证建议

### 1. 检查RfidService.ParsePackageInfo方法
确保正确解析线别和侧边：

```csharp
// 当前实现（正确）
var pipelineName = "";
var sideCode = "";

if (data.Length >= offset + 19)
{
    pipelineName = Encoding.ASCII.GetString(data, offset + 18, 1).Trim('\0');
}

if (data.Length >= offset + 20)
{
    sideCode = Encoding.ASCII.GetString(data, offset + 19, 1).Trim('\0');
}
```

### 2. 检查需要线别侧边的服务
确保以下服务正确读取和使用线别侧边：

- ✅ AutoPlcStation1Service
- ✅ AutoPlcStation2Service
- ✅ AutoPlcMesPrintService
- ✅ AutoPlcNgRequestService
- ✅ Station3SideFlowService

### 3. 测试验证
使用RFID测试界面验证：
- RFID2的位置（工位三位置4、自动收包机工位1/2、侧边1/2）应该能读到线别侧边
- RFID1的位置应该显示`[空]`或`[控制字符]`

这是**正常现象**，不是bug！
