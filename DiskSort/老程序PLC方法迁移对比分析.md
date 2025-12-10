# 老程序PLC方法迁移对比分析

## 老程序PLC读取方法清单（MainForm.cs 1519行开始）

### 方法调用顺序
```csharp
AB1();
AB2();
S7READ();
S7READ22();
S7READ2();
S7MES();
A171();
A172();
A173();
A174();
```

---

## 详细对比分析

### 1. AB1() - 工位三侧边判断1

**老程序逻辑**：
```csharp
public void AB1()
{
    // 读取DB1000.72标志位
    int DB1 = WePLC.ReadInt16("DB1000.72").Content;
    if (DB1 != 1) return;
    
    // 清除标志位
    WePLC.Write("DB1000.72", (short)0);
    
    // 读取RFID2数据，偏移111
    byte[] DataBIN = TCP2.ReadInputRegistersAsBytes(0, 95);
    Span<byte> Sides = DataBIN.AsSpan(111, 1);
    string Side = Encoding.ASCII.GetString(Sides);
    
    // 根据侧边写入控制信号
    if (Side == "A")
        WePLC.Write("DB1000.80", (short)1);
    if (Side == "B")
        WePLC.Write("DB1000.80", (short)2);
}
```

**新程序对应**：
- ❌ **未实现**
- 这个功能在新程序中缺失

**功能说明**：
- 触发条件：DB1000.72 = 1
- 读取RFID2的字节偏移111（侧边信息）
- 根据侧边A/B写入DB1000.80控制信号

---

### 2. AB2() - 工位三侧边判断2

**老程序逻辑**：
```csharp
public void AB2()
{
    // 读取DB1000.76标志位
    int DB2 = WePLC.ReadInt16("DB1000.76").Content;
    if (DB2 != 1) return;
    
    // 清除标志位
    WePLC.Write("DB1000.76", (short)0);
    
    // 读取RFID2数据，偏移141
    byte[] DataBIN = TCP2.ReadInputRegistersAsBytes(0, 95);
    Span<byte> Sides = DataBIN.AsSpan(141, 1);
    string Side = Encoding.ASCII.GetString(Sides);
    
    // 根据侧边写入控制信号
    if (Side == "A")
        WePLC.Write("DB1000.82", (short)1);
    if (Side == "B")
        WePLC.Write("DB1000.82", (short)2);
}
```

**新程序对应**：
- ❌ **未实现**
- 这个功能在新程序中缺失

**功能说明**：
- 触发条件：DB1000.76 = 1
- 读取RFID2的字节偏移141（侧边信息）
- 根据侧边A/B写入DB1000.82控制信号

---

### 3. S7READ() - 工位一分流（主要）

**老程序逻辑**：
```csharp
public void S7READ()
{
    // 读取DB1000.0标志位
    int DB1 = WePLC.ReadInt16("DB1000.0").Content;
    if (DB1 != 1) return;
    
    // 读取RFID1数据，偏移2
    byte[] DataBIN = TCP.ReadInputRegistersAsBytes(0, 80);
    byte 挡位号 = DataBIN[2];
    byte 数量1 = DataBIN[3];
    string deviceId = Encoding.ASCII.GetString(DataBIN.AsSpan(10, 10));
    
    // 清除标志位
    WePLC.Write("DB1000.0", (short)0);
    
    // 获取挡位方向
    string 挡位方向 = GearMappingSystem.GetDirection("工位一", 挡位号);
    
    // 写入控制信号
    if (挡位方向 == "直流")
        WePLC.Write("DB1000.8", (short)1);
    else if (挡位方向 == "侧流")
        WePLC.Write("DB1000.8", (short)2);
    else
        WePLC.Write("DB1000.8", (short)1); // 默认直流
}
```

**新程序对应**：
- ✅ **已实现**
- 文件：`FlowControlService.cs`
- 方法：`ProcessStation1()`

**对比结果**：
- ✅ 触发条件一致：DB1000.0 = 1
- ✅ RFID读取一致：偏移2
- ✅ 控制信号一致：DB1000.8
- ✅ 逻辑完全一致

---

### 4. S7READ22() - 工位一分流（备用）

**老程序逻辑**：
```csharp
public void S7READ22()
{
    // 读取DB1000.2标志位
    int DB2 = WePLC.ReadInt16("DB1000.2").Content;
    if (DB2 != 1) return;
    
    // 读取RFID1数据，偏移22
    byte[] DataBIN = TCP.ReadInputRegistersAsBytes(0, 45);
    byte 挡位号 = DataBIN[22];
    byte 数量2 = DataBIN[23];
    string deviceId = Encoding.ASCII.GetString(DataBIN.AsSpan(30, 10));
    
    // 清除标志位
    WePLC.Write("DB1000.2", (short)0);
    
    // 获取挡位方向
    string 挡位方向 = GearMappingSystem.GetDirection("工位一", 挡位号);
    
    // 写入控制信号
    if (挡位方向 == "直流")
        WePLC.Write("DB1000.10", (short)1);
    else if (挡位方向 == "侧流")
        WePLC.Write("DB1000.10", (short)2);
    else
        WePLC.Write("DB1000.10", (short)1); // 默认直流
}
```

**新程序对应**：
- ❌ **未实现**
- 这是工位一的备用读取逻辑

**功能说明**：
- 触发条件：DB1000.2 = 1
- 读取RFID1的字节偏移22（不同位置）
- 写入DB1000.10控制信号（不同地址）

---

### 5. S7READ2() - 工位二分流

**老程序逻辑**：
```csharp
public void S7READ2()
{
    // 读取DB1000.24标志位
    int DB1 = WePLC.ReadInt16("DB1000.24").Content;
    if (DB1 != 1) return;
    
    // 读取RFID1数据，偏移42
    byte[] DataBIN = TCP.ReadInputRegistersAsBytes(0, 80);
    byte 挡位号 = DataBIN[42];
    byte 数量21 = DataBIN[43];
    string deviceId = Encoding.ASCII.GetString(DataBIN.AsSpan(50, 10));
    
    // 清除标志位
    WePLC.Write("DB1000.24", (short)0);
    
    // 获取挡位方向
    string 挡位方向 = GearMappingSystem.GetDirection("工位二", 挡位号);
    
    // 写入控制信号
    if (挡位方向 == "直流")
        WePLC.Write("DB1000.32", (short)1);
    else if (挡位方向 == "侧流")
        WePLC.Write("DB1000.32", (short)2);
    else
        WePLC.Write("DB1000.32", (short)1); // 默认直流
}
```

**新程序对应**：
- ✅ **已实现**
- 文件：`FlowControlService.cs`
- 方法：`ProcessStation2()`

**对比结果**：
- ✅ 触发条件一致：DB1000.24 = 1
- ✅ RFID读取一致：偏移42
- ✅ 控制信号一致：DB1000.32
- ✅ 逻辑完全一致

---

### 6. S7MES() - 工位二MES打印

**老程序逻辑**：
```csharp
public async void S7MES()
{
    // 读取DB1000.26标志位（工位二）
    int DB2 = WePLC.ReadInt16("DB1000.26").Content;
    if (DB2 == 1)
    {
        byte[] DataBIN2 = TCP.ReadInputRegistersAsBytes(0, 80);
        byte 挡位号2 = DataBIN2[62];
        byte Counts2 = DataBIN2[63];
        string deviceId2 = Encoding.ASCII.GetString(DataBIN2.AsSpan(70, 10));
        
        await ProcessMesIntegration(挡位号2, Counts2, deviceId2);
        WePLC.Write("DB1000.26", (short)0);
    }
    
    // 读取DB1000.28标志位（人工打印）
    int DB3 = WePLC.ReadInt16("DB1000.28").Content;
    if (DB3 == 1)
    {
        byte[] DataBIN = TCP.ReadInputRegistersAsBytes(0, 80);
        byte 挡位号 = DataBIN[122];
        byte Counts = DataBIN[123];
        string deviceId = Encoding.ASCII.GetString(DataBIN.AsSpan(130, 10));
        
        await ProcessMesIntegration(挡位号, Counts, deviceId);
        WePLC.Write("DB1000.28", (short)0);
    }
}
```

**新程序对应**：
- ❌ **未实现**
- 这个MES打印功能在新程序中缺失

**功能说明**：
- DB1000.26：工位二MES打印请求，读取偏移62
- DB1000.28：人工打印请求，读取偏移122
- 调用MES接口上传数据

---

### 7. A171() - 工位三位置1

**老程序逻辑**：
```csharp
public async void A171()
{
    // 读取DB1000.48标志位
    int DB1 = WePLC.ReadInt16("DB1000.48").Content;
    if (DB1 != 1) return;
    
    // 清除DB1000.72
    WePLC.Write("DB1000.72", (short)0);
    
    // 读取RFID1数据，偏移142
    byte[] DataBIN = TCP.ReadInputRegistersAsBytes(0, 90);
    byte 挡位号 = DataBIN[142];
    byte Count = DataBIN[143];
    string deviceId = Encoding.ASCII.GetString(DataBIN.AsSpan(150, 10));
    
    // 清除标志位
    WePLC.Write("DB1000.48", (short)0);
    
    // 获取挡位方向
    string 挡位方向 = GearMappingSystem.GetDirection("工位三", 挡位号);
    
    // 直流
    if (挡位方向 == "直流")
        WePLC.Write("DB1000.56", (short)1);
    // 侧流 - 调用MES拦截接口
    else if (挡位方向 == "侧流")
        await ProcessMesIntegration1(挡位号, Count, deviceId);
    else
        WePLC.Write("DB1000.56", (short)1); // 默认直流
}
```

**新程序对应**：
- ✅ **已实现**
- 文件：`Station3Service.cs`
- 方法：`ProcessPosition1()`

**对比结果**：
- ✅ 触发条件一致：DB1000.48 = 1
- ✅ RFID读取一致：偏移142
- ✅ 控制信号一致：DB1000.56
- ✅ MES拦截逻辑一致
- ⚠️ 老程序有清除DB1000.72的操作，新程序未实现

---

### 8. A172() - 工位三位置2

**老程序逻辑**：
```csharp
public async void A172()
{
    // 读取DB1000.50标志位
    int DB2 = WePLC.ReadInt16("DB1000.50").Content;
    if (DB2 != 1) return;
    
    // 读取RFID1数据，偏移102
    byte[] DataBIN = TCP.ReadInputRegistersAsBytes(0, 90);
    byte 挡位号 = DataBIN[102];
    byte Count = DataBIN[103];
    string deviceId = Encoding.ASCII.GetString(DataBIN.AsSpan(110, 10));
    
    // 清除标志位
    WePLC.Write("DB1000.50", (short)0);
    
    // 获取挡位方向并处理
    string 挡位方向 = GearMappingSystem.GetDirection("工位三", 挡位号);
    
    if (挡位方向 == "直流")
        WePLC.Write("DB1000.58", (short)1);
    else if (挡位方向 == "侧流")
        await ProcessMesIntegration2(挡位号, Count, deviceId);
    else
        WePLC.Write("DB1000.58", (short)1);
}
```

**新程序对应**：
- ✅ **已实现**
- 文件：`Station3Service.cs`
- 方法：`ProcessPosition2()`

**对比结果**：
- ✅ 完全一致

---

### 9. A173() - 工位三位置3

**老程序逻辑**：
```csharp
public async void A173()
{
    // 读取DB1000.52标志位
    int DB3 = WePLC.ReadInt16("DB1000.52").Content;
    if (DB3 != 1) return;
    
    // 读取RFID1数据，偏移82
    byte[] DataBIN = TCP.ReadInputRegistersAsBytes(0, 90);
    byte 挡位号 = DataBIN[82];
    byte Count = DataBIN[83];
    string deviceId = Encoding.ASCII.GetString(DataBIN.AsSpan(90, 10));
    
    // 清除标志位
    WePLC.Write("DB1000.52", (short)0);
    
    // 获取挡位方向并处理
    string 挡位方向 = GearMappingSystem.GetDirection("工位三", 挡位号);
    
    if (挡位方向 == "直流")
        WePLC.Write("DB1000.60", (short)1);
    else if (挡位方向 == "侧流")
        await ProcessMesIntegration3(挡位号, Count, deviceId);
    else
        WePLC.Write("DB1000.60", (short)1);
}
```

**新程序对应**：
- ✅ **已实现**
- 文件：`Station3Service.cs`
- 方法：`ProcessPosition3()`

**对比结果**：
- ⚠️ **字节偏移不一致**
- 老程序：偏移82（挡位号）、90（设备ID）
- 新程序：偏移62（挡位号）、70（设备ID）
- **需要修正**

---

### 10. A174() - 工位三位置4

**老程序逻辑**：
```csharp
public async void A174()
{
    // 读取DB1000.54标志位
    int DB4 = WePLC.ReadInt16("DB1000.54").Content;
    if (DB4 != 1) return;
    
    // 读取RFID2数据，偏移2
    byte[] DataBIN = TCP2.ReadInputRegistersAsBytes(0, 75);
    byte 挡位号 = DataBIN[2];
    byte Count = DataBIN[3];
    string deviceId = Encoding.ASCII.GetString(DataBIN.AsSpan(10, 10));
    
    // 清除标志位
    WePLC.Write("DB1000.54", (short)0);
    
    // 获取挡位方向并处理
    string 挡位方向 = GearMappingSystem.GetDirection("工位三", 挡位号);
    
    if (挡位方向 == "直流")
        WePLC.Write("DB1000.62", (short)1);
    else if (挡位方向 == "侧流")
        await ProcessMesIntegration4(挡位号, Count, deviceId);
    else
        WePLC.Write("DB1000.62", (short)1);
}
```

**新程序对应**：
- ✅ **已实现**
- 文件：`Station3Service.cs`
- 方法：`ProcessPosition4()`

**对比结果**：
- ✅ 触发条件一致：DB1000.54 = 1
- ✅ 使用RFID2，偏移2
- ✅ 控制信号一致：DB1000.62
- ⚠️ 新程序使用RFID1，老程序使用RFID2
- **需要修正**

---

## 总结对比表

| 方法 | 功能 | 触发地址 | RFID | 偏移 | 控制地址 | 新程序状态 | 问题 |
|------|------|---------|------|------|---------|-----------|------|
| AB1 | 工位三侧边1 | DB1000.72 | RFID2 | 111 | DB1000.80 | ✅ 已实现 | Station3SideFlowService |
| AB2 | 工位三侧边2 | DB1000.76 | RFID2 | 141 | DB1000.82 | ✅ 已实现 | Station3SideFlowService |
| S7READ | 工位一主 | DB1000.0 | RFID1 | 2 | DB1000.8 | ✅ 已实现 | FlowControlService |
| S7READ22 | 工位一备用 | DB1000.2 | RFID1 | 22 | DB1000.10 | ✅ 已实现 | Station1BackupService |
| S7READ2 | 工位二 | DB1000.24 | RFID1 | 42 | DB1000.32 | ✅ 已实现 | FlowControlService |
| S7MES | MES打印 | DB1000.26/28 | RFID1 | 62/122 | - | ✅ 已实现 | MesPrintMonitorService |
| A171 | 工位三位置1 | DB1000.48 | RFID1 | 142 | DB1000.56 | ✅ 已实现 | ✅ 已补充DB1000.72清除 |
| A172 | 工位三位置2 | DB1000.50 | RFID1 | 102 | DB1000.58 | ✅ 已实现 | 无 |
| A173 | 工位三位置3 | DB1000.52 | RFID1 | 82 | DB1000.60 | ✅ 已修复 | ✅ 偏移已修正为82 |
| A174 | 工位三位置4 | DB1000.54 | RFID2 | 2 | DB1000.62 | ✅ 已修复 | ✅ 已修正为RFID2 |

---

## 需要修正的问题

### ✅ 严重问题（已修复）

1. **A173偏移错误** - ✅ 已修复
   - 老程序：偏移82（挡位号）、90（设备ID）
   - 新程序原错误：偏移62（挡位号）、70（设备ID）
   - 修复：已修正为82和90

2. **A174使用错误的RFID** - ✅ 已修复
   - 老程序：使用RFID2（TCP2）
   - 新程序原错误：使用RFID1（TCP）
   - 修复：已修正为RFID2，新增ProcessStation3Position4方法和ReadRfid2DataByOffset方法

### 🟡 缺失功能（需要补充）

3. **AB1() - 工位三侧边判断1**
   - 完全缺失
   - 需要新增实现

4. **AB2() - 工位三侧边判断2**
   - 完全缺失
   - 需要新增实现

5. **S7READ22() - 工位一备用读取**
   - 完全缺失
   - 需要新增实现

6. **S7MES() - MES打印功能**
   - 完全缺失
   - 需要新增实现

### ✅ 小问题（已修复）

7. **A171缺少DB1000.72清除** - ✅ 已修复
   - 老程序在A171开始时清除DB1000.72
   - 新程序原未实现
   - 修复：已在ProcessStation3Position中添加条件判断，仅位置1清除DB1000.72

---

## 修复进度

### ✅ P0 - 已完成（核心功能修复）
1. ✅ 修正A173的RFID偏移（从错误的62改为正确的82）
2. ✅ 修正A174使用的RFID（从错误的RFID1改为正确的RFID2）
3. ✅ 补充A171的DB1000.72清除操作

### ✅ P1 - 重要功能（已完成）
3. ✅ 实现S7MES() - MES打印功能（MesPrintMonitorService）
4. ✅ 实现AB1() - 工位三侧边判断1（Station3SideFlowService）
5. ✅ 实现AB2() - 工位三侧边判断2（Station3SideFlowService）
6. ✅ 实现S7READ22() - 工位一备用读取（Station1BackupService）
7. 补充A171的DB1000.72清除操作

---

## 完成情况

### ✅ 已完成的工作

1. **P0 - 严重问题修复**（2025-12-10）
   - ✅ A173偏移从62修正为82
   - ✅ A174从RFID1修正为RFID2
   - ✅ 补充A171的DB1000.72清除操作

2. **P1 - 重要功能实现**（2025-12-10）
   - ✅ AB1() - 工位三侧边判断1（Station3SideFlowService）
   - ✅ AB2() - 工位三侧边判断2（Station3SideFlowService）
   - ✅ S7READ22() - 工位一备用读取（Station1BackupService）
   - ✅ S7MES() - MES打印功能（MesPrintMonitorService）

### 下一步行动

1. **完整测试所有PLC读取逻辑**
   - 测试工位一主读取和备用读取
   - 测试工位二分流和MES打印
   - 测试工位三的4个位置和侧边判断
2. **验证MES接口调用**
   - 测试MES拦截接口
   - 测试MES打印接口
3. **实际环境部署和验证**

---

## 修复详情

### 修复时间
2025-12-10

### 修复内容

#### 1. A173偏移修正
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

#### 2. A174 RFID修正
- 新增`ProcessStation3Position4`方法，专门处理位置4（使用RFID2）
- 新增`ReadRfid2DataByOffset`方法，从RFID2读取数据
- 修改`ProcessPosition4`调用新方法

```csharp
// 修改前
private async Task ProcessPosition4(CancellationToken ct)
{
    await ProcessStation3Position(  // ❌ 使用RFID1
        flagAddress: "DB1000.54",
        controlAddress: "DB1000.62",
        rfidOffset: 22,
        position: 4,
        ct);
}

// 修改后
private async Task ProcessPosition4(CancellationToken ct)
{
    await ProcessStation3Position4(  // ✅ 使用RFID2
        flagAddress: "DB1000.54",
        controlAddress: "DB1000.62",
        rfidOffset: 2,
        position: 4,
        ct);
}
```

#### 3. A171 DB1000.72清除补充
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
