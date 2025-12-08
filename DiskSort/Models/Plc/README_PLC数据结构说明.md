# PLC数据结构说明

## 框架要求

PLC数据结构必须实现 `IPlcAddressStruct` 接口，并使用以下特性：

### 1. DataStruct 特性
```csharp
[DataStruct(Size = 800, OffsetUnit = 2, ByteFormat = ByteFormat.CDAB)]
```
- **Size**: 数据块大小（字节数）
- **OffsetUnit**: 偏移单位（2表示以Word为单位，1个Word=2字节）
- **ByteFormat**: 字节格式（CDAB表示字节序）

### 2. DataPoint 特性
```csharp
[DataPoint(Offset = 0)]
```
- **Offset**: 数据点偏移量（以OffsetUnit为单位）

### 3. DataDisplay 特性
```csharp
[DataDisplay("工位1请求标志", "DB1001.0")]
```
- 第一个参数：显示名称
- 第二个参数：PLC地址描述

## AutoPlcDataStruct (DB1001)

### 地址映射表

| 字节地址 | Word偏移 | 数据类型 | 属性名 | 说明 |
|---------|---------|---------|--------|------|
| DB1001.0 | 0 | int | Station1RequestFlag | 工位1请求标志 |
| DB1001.4 | 2 | int | Station2RequestFlag | 工位2请求标志 |
| DB1001.8 | 4 | int | Station1Response | 工位1响应 |
| DB1001.12 | 6 | int | Station2Response | 工位2响应 |
| DB1001.528 | 264 | int | MesPrintRequestFlag | MES打印请求标志 |
| DB1001.532 | 266 | int | MesPrintResponse | MES打印响应 |
| DB1001.792 | 396 | int | NgRequestFlag | NG请求标志 |
| DB1001.796 | 398 | int | NgResponse | NG响应 |
| DB1001.1064 | 532 | int | ScanResultFlag | 扫码结果标志 |
| DB1001.1316 | 658 | int | ScanResponse | 扫码响应 |
| DB1001.1320 | 660 | int | Heartbeat | 心跳 |

### 偏移量计算
```
Word偏移 = 字节地址 / 2
例如：DB1001.528 → 528 / 2 = 264
```

### 使用示例
```csharp
// 在服务中访问
var plcService = app.IOC.Get<AutoPlcService>();
var data = plcService.Data;

// 检查请求标志
if (data.HasMesPrintRequest)
{
    // 处理MES打印请求
}

// 写入响应
data.MesPrintResponse = 1;
```

## WePlcDataStruct (DB1000)

### 地址映射表

| 字节地址 | Word偏移 | 数据类型 | 属性名 | 说明 |
|---------|---------|---------|--------|------|
| DB1000.0 | 0 | short | Station1Request1 | 工位一请求1 |
| DB1000.2 | 1 | short | Station1Request2 | 工位一请求2 |
| DB1000.8 | 4 | short | Station1Response1 | 工位一响应1 |
| DB1000.10 | 5 | short | Station1Response2 | 工位一响应2 |
| DB1000.24 | 12 | short | Station2Request | 工位二请求 |
| DB1000.26 | 13 | short | Station2MesRequest1 | 工位二MES请求1 |
| DB1000.28 | 14 | short | Station2MesRequest2 | 工位二MES请求2 |
| DB1000.32 | 16 | short | Station2Response | 工位二响应 |
| DB1000.48 | 24 | short | Station3Request1 | 工位三请求1 |
| DB1000.50 | 25 | short | Station3Request2 | 工位三请求2 |
| DB1000.52 | 26 | short | Station3Request3 | 工位三请求3 |
| DB1000.54 | 27 | short | Station3Request4 | 工位三请求4 |
| DB1000.56 | 28 | short | Station3Response1 | 工位三响应1 |
| DB1000.58 | 29 | short | Station3Response2 | 工位三响应2 |
| DB1000.60 | 30 | short | Station3Response3 | 工位三响应3 |
| DB1000.62 | 31 | short | Station3Response4 | 工位三响应4 |
| DB1000.72 | 36 | short | A19SideRequest1 | A19侧边请求1 |
| DB1000.76 | 38 | short | A19SideRequest2 | A19侧边请求2 |
| DB1000.80 | 40 | short | A19SideResponse1 | A19侧边响应1 |
| DB1000.82 | 41 | short | A19SideResponse2 | A19侧边响应2 |
| DB1000.144 | 72 | short | Heartbeat | 心跳 |

### 使用示例
```csharp
// 在服务中访问
var plcService = app.IOC.Get<WePlcService>();
var data = plcService.Data;

// 检查请求标志
if (data.HasStation1Request1)
{
    // 处理工位一请求
}

// 写入响应
data.Station1Response1 = 1;
```

## 辅助方法

两个数据结构都提供了便捷的辅助方法：

```csharp
// AutoPlcDataStruct
bool HasStation1Request
bool HasStation2Request
bool HasMesPrintRequest
bool HasNgRequest

// WePlcDataStruct
bool HasStation1Request1
bool HasStation1Request2
bool HasStation2Request
bool HasStation2MesRequest1
bool HasStation2MesRequest2
bool HasStation3Request1
bool HasStation3Request2
bool HasStation3Request3
bool HasStation3Request4
bool HasA19SideRequest1
bool HasA19SideRequest2
```

## 注意事项

1. **偏移量单位**: 框架使用Word（2字节）作为偏移单位
2. **字节序**: 使用CDAB格式（大端序）
3. **自动序列化**: 框架会自动处理数据的序列化和反序列化
4. **类型安全**: 使用属性而非字段，支持属性变更通知
5. **部分类**: 使用 `partial class` 允许扩展功能

## 数据读写流程

### 读取流程
```
1. BasePlcService.ReadPlcData()
   ↓
2. Plc.ReadAsync(address, length)
   ↓
3. ProcessPlcData(dataBytes)
   ↓
4. Data.Deserialize(dataBytes) [框架自动处理]
   ↓
5. 数据可用于业务逻辑
```

### 写入流程
```
1. 业务服务修改 Data 属性
   ↓
2. 调用 Plc.WriteAsync(address, value)
   ↓
3. PLC接收数据
```

## 扩展示例

如果需要添加新的数据点：

```csharp
[DataDisplay("新数据点", "DB1001.1500")]
[DataPoint(Offset = 750)]  // 1500/2 = 750
public int NewDataPoint { get; set; }

// 添加辅助方法
public bool HasNewDataPoint => NewDataPoint == 1;
```
