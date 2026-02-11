# AddressParser 地址解析器

## 概述

AddressParser 是一个静态工具类，用于将自定义地址格式转换为西门子PLC标准格式。支持两种地址格式的自动识别和解析。

## 支持的地址格式

### 1. 立库格式 (4位字节偏移)

用于立库PLC，数字串长度通常 > 7位。

**格式**: `DBnBit-{DB块号}{字节偏移4位}{位偏移1位}`

**示例**:
```
DBnBit-1900000  → DB19.0.0   (DB19, 字节0, 位0)
DBnBit-1900107  → DB19.10.7  (DB19, 字节10, 位7)
DBnBit-1902547  → DB19.254.7 (DB19, 字节254, 位7)
DBnBit-25015307 → DB250.1530.7 (DB250, 字节1530, 位7)
```

### 2. 流水线格式 (5位字节偏移)

用于流水线PLC，数字串长度通常 <= 7位。

**格式**: `DBnBit-{DB块号}{字节偏移5位}{位偏移1位}`

**示例**:
```
DBnBit-247661 → DB2.4766.1 (DB2, 字节4766, 位1)
DBnBit-251780 → DB2.5178.0 (DB2, 字节5178, 位0)
DBnBit-247667 → DB2.4766.7 (DB2, 字节4766, 位7)
DBnBit-251594 → DB2.5159.4 (DB2, 字节5159, 位4)
```

## 自动识别规则

解析器会根据数字串长度自动选择格式：

- **数字串长度 <= 7位**: 使用流水线格式 (5位字节偏移)
- **数字串长度 > 7位**: 使用立库格式 (4位字节偏移)

## 使用示例

### 基本解析
```csharp
using DiskSort.DataCollection.Infrastructure;
using DiskSort.DataCollection.Models;

// 解析立库地址
var address1 = AddressParser.Parse("DBnBit-1900107");
Console.WriteLine(address1.FullAddress);  // 输出: DB19.10.7

// 解析流水线地址
var address2 = AddressParser.Parse("DBnBit-247661");
Console.WriteLine(address2.FullAddress);  // 输出: DB2.4766.1
```

### 批量解析
```csharp
var addresses = new List<string>
{
    "DBnBit-1900000",  // 立库格式
    "DBnBit-247661",   // 流水线格式
    "DBnBit-251780"    // 流水线格式
};

var results = AddressParser.ParseBatch(addresses);
foreach (var addr in results)
{
    Console.WriteLine(addr.FullAddress);
}
```

### 验证地址
```csharp
// 使用 Validate 方法
bool isValid = AddressParser.Validate("DBnBit-247661");
if (isValid)
{
    Console.WriteLine("地址格式有效");
}

// 使用 TryParse 方法
if (AddressParser.TryParse("DBnBit-247661", out var address))
{
    Console.WriteLine($"解析成功: {address.FullAddress}");
}
else
{
    Console.WriteLine("解析失败");
}
```

## 地址转换示例

### 立库格式示例

| 自定义格式 | 西门子格式 | 说明 |
|-----------|-----------|------|
| DBnBit-1900000 | DB19.0.0 | DB块19, 字节0, 位0 |
| DBnBit-1900107 | DB19.10.7 | DB块19, 字节10, 位7 |
| DBnBit-1902547 | DB19.254.7 | DB块19, 字节254, 位7 |
| DBnBit-25015307 | DB250.1530.7 | DB块250, 字节1530, 位7 |

### 流水线格式示例

| 自定义格式 | 西门子格式 | 说明 |
|-----------|-----------|------|
| DBnBit-247661 | DB2.4766.1 | DB块2, 字节4766, 位1 |
| DBnBit-251780 | DB2.5178.0 | DB块2, 字节5178, 位0 |
| DBnBit-247667 | DB2.4766.7 | DB块2, 字节4766, 位7 |
| DBnBit-251594 | DB2.5159.4 | DB块2, 字节5159, 位4 |

## 解析规则详解

### 立库格式解析 (数字串 > 7位)

从右往左解析：
1. 最后1位 → 位偏移
2. 倒数2-5位(4位) → 字节偏移
3. 其余位 → DB块号

示例: `DBnBit-1900107`
- 数字串: `1900107` (7位)
- 位偏移: `7` (最后1位)
- 字节偏移: `0010` (倒数2-5位) = 10
- DB块号: `19` (其余位)
- 结果: DB19.10.7

### 流水线格式解析 (数字串 <= 7位)

从右往左解析：
1. 最后1位 → 位偏移
2. 倒数2-6位(5位) → 字节偏移
3. 其余位 → DB块号

示例: `DBnBit-247661`
- 数字串: `247661` (6位)
- 位偏移: `1` (最后1位)
- 字节偏移: `04766` (倒数2-6位) = 4766
- DB块号: `2` (其余位)
- 结果: DB2.4766.1

## 错误处理

### ArgumentNullException
当地址为空或null时抛出:
```csharp
try
{
    AddressParser.Parse(null);
}
catch (ArgumentNullException ex)
{
    Console.WriteLine("地址不能为空");
}
```

### FormatException
当地址格式不正确时抛出:
```csharp
try
{
    AddressParser.Parse("InvalidFormat");
}
catch (FormatException ex)
{
    Console.WriteLine($"地址格式无效: {ex.Message}");
}
```

### ArgumentOutOfRangeException
当地址值超出范围时抛出:
```csharp
try
{
    AddressParser.Parse("DBnBit-100000000");  // DB块号超出范围
}
catch (ArgumentOutOfRangeException ex)
{
    Console.WriteLine($"地址值超出范围: {ex.Message}");
}
```

## 范围限制

- **DB块号**: 1-999
- **字节偏移**: 0-65535
- **位偏移**: 0-7

## API 参考

### Parse(string customAddress)
解析自定义格式地址到西门子地址。自动识别立库或流水线格式。

**参数:**
- `customAddress`: 自定义格式地址字符串

**返回:**
- `SiemensAddress`: 解析后的西门子地址对象

**异常:**
- `ArgumentNullException`: 地址为空
- `FormatException`: 地址格式无效
- `ArgumentOutOfRangeException`: 地址值超出范围

### ParseBatch(IEnumerable<string> customAddresses)
批量解析地址。

**参数:**
- `customAddresses`: 自定义格式地址列表

**返回:**
- `List<SiemensAddress>`: 解析后的地址列表（跳过无效地址）

### Validate(string customAddress)
验证地址格式是否有效。

**参数:**
- `customAddress`: 自定义格式地址字符串

**返回:**
- `bool`: 格式有效返回true，否则返回false

### TryParse(string customAddress, out SiemensAddress? result)
尝试解析地址，不抛出异常。

**参数:**
- `customAddress`: 自定义格式地址字符串
- `result`: 解析结果（输出参数）

**返回:**
- `bool`: 解析成功返回true，否则返回false

## 性能考虑

- 使用编译的正则表达式提高性能
- 批量解析时，无效地址会被跳过并记录到控制台
- 所有方法都是静态的，无需实例化
- 自动格式识别无额外性能开销

## 配置文件示例

### 立库报警配置 (立库报警配置.csv)
```csv
地址,描述
DBnBit-1900000,吸真空超时报警
DBnBit-1900001,吹真空超时报警
DBnBit-1900107,检测到上料口无料，请排查！
```

### 流水线报警配置 (流水线报警配置.csv)
```csv
地址,描述
DBnBit-247661,急停异常A11
DBnBit-251780,F6旋转到位感应器异常，请检查
DBnBit-247667,气缸2原点异常A11
```

## 测试

运行单元测试:
```csharp
AddressParserTests.RunAllTests();
```

## 相关类

- `SiemensAddress`: 西门子地址模型类
- `AlarmDefinition`: 报警定义类（使用AddressParser解析地址）
- `AlarmConfigLoader`: 报警配置加载器（使用AddressParser批量解析）
