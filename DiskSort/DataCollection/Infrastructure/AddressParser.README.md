# AddressParser 地址解析器

## 概述

AddressParser 是一个静态工具类，用于将自定义地址格式转换为西门子PLC标准格式。

## 地址格式

### 自定义格式
```
DBnBit-XXYYZZ
```

其中:
- `XX`: DB块号 (1-999，可以是1-3位数字)
- `YY`: 字节偏移 (0-65535，固定5位数字，不足前面补0)
- `ZZ`: 位偏移 (0-7，固定1位数字)

### 西门子格式
```
DB.XX.YY.Z
```

## 使用示例

### 基本解析
```csharp
using DiskSort.DataCollection.Infrastructure;
using DiskSort.DataCollection.Models;

// 解析单个地址
var address = AddressParser.Parse("DBnBit-1900000");
Console.WriteLine(address.FullAddress);  // 输出: DB19.0.0
Console.WriteLine(address.DbBlock);      // 输出: 19
Console.WriteLine(address.ByteOffset);   // 输出: 0
Console.WriteLine(address.BitOffset);    // 输出: 0
```

### 批量解析
```csharp
var addresses = new List<string>
{
    "DBnBit-1900000",
    "DBnBit-1900024",
    "DBnBit-2000000"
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
bool isValid = AddressParser.Validate("DBnBit-1900000");
if (isValid)
{
    Console.WriteLine("地址格式有效");
}

// 使用 TryParse 方法
if (AddressParser.TryParse("DBnBit-1900000", out var address))
{
    Console.WriteLine($"解析成功: {address.FullAddress}");
}
else
{
    Console.WriteLine("解析失败");
}
```

## 地址转换示例

| 自定义格式 | 西门子格式 | 说明 |
|-----------|-----------|------|
| DBnBit-1900000 | DB19.0.0 | DB块19, 字节0, 位0 |
| DBnBit-1900024 | DB19.2.4 | DB块19, 字节2, 位4 |
| DBnBit-1900007 | DB19.0.7 | DB块19, 字节0, 位7 |
| DBnBit-100000 | DB1.0.0 | DB块1, 字节0, 位0 |
| DBnBit-99900000 | DB999.0.0 | DB块999, 字节0, 位0 |
| DBnBit-1655350 | DB1.65535.0 | DB块1, 字节65535, 位0 |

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
解析自定义格式地址到西门子地址。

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

## 测试

运行单元测试:
```csharp
AddressParserTests.RunAllTests();
```

## 相关类

- `SiemensAddress`: 西门子地址模型类
- `AlarmDefinition`: 报警定义类（使用AddressParser解析地址）
- `AlarmConfigLoader`: 报警配置加载器（使用AddressParser批量解析）
