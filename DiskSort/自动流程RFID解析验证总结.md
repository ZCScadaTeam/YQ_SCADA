# 自动流程RFID解析验证总结

## 验证目的
确认所有业务服务中的RFID读取和解析逻辑都使用了正确的数据布局。

## 正确的数据布局
```
字节X+0: 挡位号
字节X+1: 数量
字节X+2~X+7: 保留（6字节）
字节X+8~X+17: 设备ID（10字节ASCII）
字节X+18: 线别（1字节ASCII）
字节X+19: 侧边（1字节ASCII）
```

## 验证结果

### ✅ 所有服务都已正确实现

| 服务 | 文件 | RFID | 偏移 | 解析方式 | 状态 |
|------|------|------|------|---------|------|
| FlowControlService | FlowControlService.cs | RFID1 | 2 | 绝对偏移 | ✅ 正确 |
| FlowControlService | FlowControlService.cs | RFID1 | 42 | 绝对偏移 | ✅ 正确 |
| Station3Service | Station3Service.cs | RFID1 | 142/102/82 | 相对偏移 | ✅ 正确 |
| Station3Service | Station3Service.cs | RFID2 | 2 | 相对偏移 | ✅ 正确 |
| Station3SideFlowService | Station3SideFlowService.cs | RFID2 | 111/141 | 绝对偏移 | ✅ 正确 |
| Station1BackupService | Station1BackupService.cs | RFID1 | 22 | 绝对偏移 | ✅ 正确 |
| MesPrintMonitorService | MesPrintMonitorService.cs | RFID1 | 62/122 | 绝对偏移 | ✅ 正确 |
| AutoPlcStation1Service | AutoPlcStation1Service.cs | RFID2 | 32 | 绝对偏移 | ✅ 正确 |
| AutoPlcStation2Service | AutoPlcStation2Service.cs | RFID2 | 152 | 绝对偏移 | ✅ 正确 |

## 详细验证

### 1. FlowControlService（工位一、工位二）

#### 工位一（偏移2）
```csharp
var rfidBytes = await _rfidService.ReadRfid1DataAsync(0, 80);
var gearNumber = rfidBytes[2];           // ✅ 绝对偏移2
var quantity = rfidBytes[3];             // ✅ 绝对偏移3
var deviceId = Encoding.ASCII.GetString(rfidBytes, 10, 10);  // ✅ 绝对偏移10
```
**验证**：2+8=10 ✅ 正确

#### 工位二（偏移42）
```csharp
var rfidBytes = await _rfidService.ReadRfid2DataAsync(0, 80);
var gearNumber = rfidBytes[42];          // ✅ 绝对偏移42
var quantity = rfidBytes[43];            // ✅ 绝对偏移43
var deviceId = Encoding.ASCII.GetString(rfidBytes, 50, 10);  // ✅ 绝对偏移50
```
**验证**：42+8=50 ✅ 正确

### 2. Station3Service（工位三4个位置）

#### 通用解析方法（使用相对偏移）
```csharp
var rfidBytes = await _rfidService.ReadRfid1DataAsync(0, offset + 20);
var gearNumber = rfidBytes[offset];      // ✅ 相对偏移0
var quantity = rfidBytes[offset + 1];    // ✅ 相对偏移1
var deviceId = Encoding.ASCII.GetString(rfidBytes, offset + 8, 10);  // ✅ 相对偏移8
```
**验证**：offset+0, offset+1, offset+8 ✅ 正确

#### 位置1（偏移142）
- 挡位号：rfidBytes[142] → 142+0 ✅
- 数量：rfidBytes[143] → 142+1 ✅
- 设备ID：rfidBytes[150~159] → 142+8 ✅

#### 位置2（偏移102）
- 挡位号：rfidBytes[102] → 102+0 ✅
- 数量：rfidBytes[103] → 102+1 ✅
- 设备ID：rfidBytes[110~119] → 102+8 ✅

#### 位置3（偏移82）
- 挡位号：rfidBytes[82] → 82+0 ✅
- 数量：rfidBytes[83] → 82+1 ✅
- 设备ID：rfidBytes[90~99] → 82+8 ✅

#### 位置4（偏移2，RFID2）
- 挡位号：rfidBytes[2] → 2+0 ✅
- 数量：rfidBytes[3] → 2+1 ✅
- 设备ID：rfidBytes[10~19] → 2+8 ✅

### 3. Station3SideFlowService（侧边判断）

#### AB1（偏移111）
```csharp
var rfidBytes = await _rfidService.ReadRfid2DataAsync(0, 120);
var side = Encoding.ASCII.GetString(rfidBytes, 111, 1);  // ✅ 绝对偏移111
```
**验证**：111是侧边数据的绝对位置 ✅ 正确

#### AB2（偏移141）
```csharp
var rfidBytes = await _rfidService.ReadRfid2DataAsync(0, 150);
var side = Encoding.ASCII.GetString(rfidBytes, 141, 1);  // ✅ 绝对偏移141
```
**验证**：141是侧边数据的绝对位置 ✅ 正确

### 4. Station1BackupService（工位一备用）

#### 偏移22
```csharp
var rfidBytes = await _rfidService.ReadRfid1DataAsync(0, 45);
var gearNumber = rfidBytes[22];          // ✅ 绝对偏移22
var quantity = rfidBytes[23];            // ✅ 绝对偏移23
var deviceId = Encoding.ASCII.GetString(rfidBytes, 30, 10);  // ✅ 绝对偏移30
```
**验证**：22+8=30 ✅ 正确

### 5. MesPrintMonitorService（MES打印监控）

#### 工位二MES（偏移62）
```csharp
var rfidBytes = await _rfidService.ReadRfid1DataAsync(0, 80);
var gearNumber = rfidBytes[62];          // ✅ 绝对偏移62
var quantity = rfidBytes[63];            // ✅ 绝对偏移63
var deviceId = Encoding.ASCII.GetString(rfidBytes, 70, 10);  // ✅ 绝对偏移70
```
**验证**：62+8=70 ✅ 正确

#### 人工打印（偏移122）
```csharp
var rfidBytes = await _rfidService.ReadRfid1DataAsync(0, 145);
var gearNumber = rfidBytes[122];         // ✅ 绝对偏移122
var quantity = rfidBytes[123];           // ✅ 绝对偏移123
var deviceId = Encoding.ASCII.GetString(rfidBytes, 130, 10);  // ✅ 绝对偏移130
```
**验证**：122+8=130 ✅ 正确

### 6. AutoPlcStation1Service（自动收包机工位1）

#### 偏移32
```csharp
var rfidBytes = await _rfidService.ReadRfid2DataAsync(0, 101);
var gearNumber = rfidBytes[32];          // ✅ 绝对偏移32
var quantity = rfidBytes[33];            // ✅ 绝对偏移33
var deviceId = Encoding.ASCII.GetString(rfidBytes, 40, 10);  // ✅ 绝对偏移40
var line = Encoding.ASCII.GetString(rfidBytes, 50, 1);       // ✅ 绝对偏移50
var side = Encoding.ASCII.GetString(rfidBytes, 51, 1);       // ✅ 绝对偏移51
```
**验证**：
- 32+8=40 ✅ 设备ID正确
- 32+18=50 ✅ 线别正确
- 32+19=51 ✅ 侧边正确

### 7. AutoPlcStation2Service（自动收包机工位2）

#### 偏移152
```csharp
var rfidBytes = await _rfidService.ReadRfid2DataAsync(0, 182);
var gearNumber = rfidBytes[152];         // ✅ 绝对偏移152
var quantity = rfidBytes[153];           // ✅ 绝对偏移153
var deviceId = Encoding.ASCII.GetString(rfidBytes, 160, 10); // ✅ 绝对偏移160
var line = Encoding.ASCII.GetString(rfidBytes, 170, 1);      // ✅ 绝对偏移170
var side = Encoding.ASCII.GetString(rfidBytes, 171, 1);      // ✅ 绝对偏移171
```
**验证**：
- 152+8=160 ✅ 设备ID正确
- 152+18=170 ✅ 线别正确
- 152+19=171 ✅ 侧边正确

## 验证方法

### 绝对偏移验证公式
```
设备ID偏移 = 挡位号偏移 + 8
线别偏移 = 挡位号偏移 + 18
侧边偏移 = 挡位号偏移 + 19
```

### 相对偏移验证公式
```
挡位号 = data[offset + 0]
数量 = data[offset + 1]
设备ID = data[offset + 8 ~ offset + 17]
线别 = data[offset + 18]
侧边 = data[offset + 19]
```

## 结论

✅ **所有业务服务的RFID解析逻辑都已正确实现**

所有服务都遵循了正确的数据布局规律：
- 使用绝对偏移的服务：正确计算了设备ID、线别、侧边的绝对位置
- 使用相对偏移的服务：正确使用了+0, +1, +8, +18, +19的相对偏移

## 不需要修改的原因

1. **已经正确**：所有服务在迁移时就已经参考老程序使用了正确的偏移
2. **验证通过**：每个服务的偏移计算都符合数据布局规律
3. **与老程序一致**：所有偏移值都与老程序中的实现完全一致

## 相关修复

虽然业务服务不需要修改，但以下组件已经修复：

1. ✅ **RfidService.ParsePackageInfo**：已更新为正确的相对偏移
2. ✅ **RfidTestViewModel.ParseRfidData**：已更新为正确的相对偏移
3. ✅ **RfidService读取功能码**：已从X=3改为X=4

## 测试建议

虽然代码已验证正确，但建议进行以下测试：

1. **单元测试**：使用模拟数据测试每个服务的解析逻辑
2. **集成测试**：使用RFID模拟器测试完整流程
3. **实际测试**：在实际设备上验证数据读取和解析

## 完成时间
2024年12月10日

## 相关文档
- `RFID数据布局修复说明.md` - 数据布局详细说明
- `RFID读取功能码修复说明.md` - Modbus功能码修复
- `RFID测试功能实现总结.md` - RFID测试功能
