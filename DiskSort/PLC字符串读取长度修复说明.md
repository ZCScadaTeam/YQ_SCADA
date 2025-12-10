# PLC字符串读取长度修复说明

## 问题描述

在`AutoPlcMesPrintService`和`AutoPlcNgRequestService`中，读取PLC字符串时没有指定长度参数，导致读取失败或读取到空字符串。

```csharp
// 问题代码
var plcDataString = await _autoPlcService.ReadStringAsync("DB1001.536", ct);
```

## 根本原因

### 西门子PLC STRING类型格式

西门子PLC的STRING类型有特定的数据结构：
- **字节0**: 最大长度（Max Length）
- **字节1**: 当前长度（Current Length）
- **字节2-N**: 实际字符数据

例如，一个最大长度为254的STRING：
```
[254] [15] [1] [2] [,] [1] [0] [0] [,] [D] [E] [V] [0] [0] [1] ...
 ↑     ↑    ← 实际字符数据开始
 最大  当前
 长度  长度
```

### HSL库的ReadString方法

```csharp
Task<OperateResult<string>> ReadStringAsync(string address, ushort length = 0)
```

- **length参数**: 指定STRING的最大长度
- **默认值0**: 当length=0时，HSL库会尝试自动检测，但可能不可靠
- **推荐做法**: 明确指定长度，通常使用254（西门子PLC STRING的默认最大长度）

## 修复方案

### 1. 更新AutoPlcService.ReadStringAsync方法

**文件**: `Services/Communication/AutoPlcService.cs`

```csharp
/// <summary>
/// 读取字符串
/// </summary>
/// <param name="address">PLC地址</param>
/// <param name="length">字符串最大长度（西门子PLC STRING类型，默认254）</param>
/// <param name="ct">取消令牌</param>
public async Task<string> ReadStringAsync(string address, ushort length = 254, CancellationToken ct = default)
{
    var result = await Plc.ReadStringAsync(address, length);
    if (!result.IsSuccess)
    {
        Logger.Error($"读取字符串失败: {address}, {result.Message}");
        throw new Exception($"读取失败: {result.Message}");
    }
    return result.Content;
}
```

**改动**：
- 添加`length`参数，默认值254
- 传递`length`参数给底层的`Plc.ReadStringAsync`

### 2. 更新AutoPlcMesPrintService

**文件**: `Services/Business/AutoPlcMesPrintService.cs`

```csharp
// 读取PLC发送的数据字符串（DB1001.536）
// 西门子PLC STRING类型：前2字节是长度信息，后面是字符数据
// 数据格式："挡位号,数量,设备ID,线别,侧边" 约30字符，使用默认254长度
var plcDataString = await _autoPlcService.ReadStringAsync("DB1001.536", 254, ct);
_logger.Info($"读取PLC地址:DB1001.536数据：{plcDataString}");
```

**改动**：
- 明确指定长度为254
- 添加注释说明数据格式

### 3. 更新AutoPlcNgRequestService

**文件**: `Services/Business/AutoPlcNgRequestService.cs`

```csharp
// 读取数据字符串（DB1001.800）
// 西门子PLC STRING类型：前2字节是长度信息，后面是字符数据
// 数据格式："挡位号,数量,设备ID,线别,侧边" 约30字符，使用默认254长度
var dataString = await _autoPlcService.ReadStringAsync("DB1001.800", 254, ct);
_logger.Info($"读取DB1001.800数据：{dataString}");
```

**改动**：
- 明确指定长度为254
- 添加注释说明数据格式

## PLC字符串地址对比

| 地址 | 用途 | 数据格式 | 最大长度 | 服务 |
|------|------|---------|---------|------|
| DB1001.16 | 工位1数据 | "挡位号,数量,设备ID,线别,侧边" | 254 | AutoPlcStation1Service（写入） |
| DB1001.272 | 工位2数据 | "挡位号,数量,设备ID,线别,侧边" | 254 | AutoPlcStation2Service（写入） |
| DB1001.536 | MES打印数据 | "挡位号,数量,设备ID,线别,侧边" | 254 | AutoPlcMesPrintService（读取） |
| DB1001.800 | NG请求数据 | "挡位号,数量,设备ID,线别,侧边" | 254 | AutoPlcNgRequestService（读取） |
| DB1001.1324 | 扫码结果 | 条码字符串 | 254 | AutoPlcMesPrintService（写入） |

## 数据流向

### MES打印流程
```
AutoPlcStation1/2Service
    ↓ 写入字符串
DB1001.16/272 (PLC内部处理)
    ↓ PLC复制到
DB1001.536
    ↓ 读取字符串（需要指定长度254）
AutoPlcMesPrintService
    ↓ 解析并上传MES
```

### NG请求流程
```
PLC内部逻辑
    ↓ 写入字符串
DB1001.800
    ↓ 读取字符串（需要指定长度254）
AutoPlcNgRequestService
    ↓ 解析并写入FID
```

## 老程序对比

### 老程序代码
```csharp
string DB3 = PLC22.ReadString("DB1001.536").Content;
string DB2 = PLC22.ReadString("DB1001.800").Content;
```

**分析**：
- 老程序也没有明确指定长度
- 但HSL库的旧版本可能有不同的默认行为
- 或者老程序的PLC配置中STRING长度已经固定

### 新程序改进
```csharp
var plcDataString = await _autoPlcService.ReadStringAsync("DB1001.536", 254, ct);
var dataString = await _autoPlcService.ReadStringAsync("DB1001.800", 254, ct);
```

**优势**：
- 明确指定长度，避免自动检测失败
- 代码更清晰，易于维护
- 与西门子PLC STRING标准一致

## 测试验证

### 验证步骤

1. **启动程序**，观察日志
2. **触发MES打印请求**（DB1001.528=1）
3. **检查日志**：
   ```
   [AutoPlcMesPrint] 读取PLC地址:DB1001.536数据：12,100,DEV001-P1,A,B
   ```
4. **触发NG请求**（DB1001.792=1）
5. **检查日志**：
   ```
   [AutoPlcNgRequest] 读取DB1001.800数据：12,100,DEV001-P1,A,B
   ```

### 预期结果

- ✅ 能够正确读取字符串内容
- ✅ 日志显示完整的数据格式
- ✅ MES上传成功
- ✅ FID写入成功

## 注意事项

1. **长度参数**：
   - 西门子PLC STRING默认最大长度254
   - 如果PLC中定义了不同长度，需要相应调整
   - 长度参数指的是最大长度，不是实际字符数

2. **字符编码**：
   - 西门子PLC使用ASCII编码
   - 中文字符可能需要特殊处理

3. **空字符串**：
   - 如果读取到空字符串，检查PLC是否已写入数据
   - 检查PLC地址是否正确

4. **超时设置**：
   - 确保PLC连接超时设置合理（当前1400ms）
   - 字符串读取可能比数值读取慢

## 完成状态

✅ AutoPlcService.ReadStringAsync添加length参数（默认254）  
✅ AutoPlcMesPrintService更新DB1001.536读取  
✅ AutoPlcNgRequestService更新DB1001.800读取  
✅ 编译通过，无错误  
✅ 添加详细注释说明  

字符串读取长度问题已修复，现在应该能够正确读取PLC字符串数据。
