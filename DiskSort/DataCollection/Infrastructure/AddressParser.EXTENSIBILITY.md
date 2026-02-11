# 地址解析器扩展指南

## 概述

系统采用策略模式设计，支持多种地址解析器的灵活扩展，符合开闭原则（Open-Closed Principle）。

## 架构设计

### 核心组件

1. **IAddressParser** - 地址解析器接口
2. **AddressParserFactory** - 解析器工厂
3. **具体解析器实现**:
   - `AutoDetectAddressParser` - 自动检测格式（默认）
   - `WarehouseAddressParser` - 立库格式（4位字节偏移）
   - `FlowLineAddressParser` - 流水线格式（5位字节偏移）

### 类图

```
IAddressParser (接口)
    ├── AutoDetectAddressParser
    ├── WarehouseAddressParser
    ├── FlowLineAddressParser
    └── [自定义解析器...]

AddressParserFactory
    └── 管理所有解析器实例
```

## 内置解析器

### 1. AutoDetect（自动检测）

**名称**: `AutoDetect`  
**描述**: 根据地址长度自动选择格式  
**规则**:
- 数字串 ≤ 7位 → 流水线格式（5位字节偏移）
- 数字串 > 7位 → 立库格式（4位字节偏移）

**示例**:
```
DBnBit-247661  → DB2.4766.1  (自动识别为流水线)
DBnBit-1900107 → DB19.10.7   (自动识别为立库)
```

### 2. Warehouse（立库格式）

**名称**: `Warehouse`  
**描述**: 固定使用4位字节偏移  
**格式**: `DBnBit-{DB块号}{字节偏移4位}{位偏移1位}`

**示例**:
```
DBnBit-1900000 → DB19.0.0
DBnBit-1900107 → DB19.10.7
DBnBit-25015307 → DB250.1530.7
```

### 3. FlowLine（流水线格式）

**名称**: `FlowLine`  
**描述**: 固定使用5位字节偏移  
**格式**: `DBnBit-{DB块号}{字节偏移5位}{位偏移1位}`

**示例**:
```
DBnBit-247661 → DB2.4766.1
DBnBit-251780 → DB2.5178.0
```

## 配置使用

### PlcConfig.json 配置

```json
{
  "PlcConfigs": [
    {
      "Name": "立库1",
      "IpAddress": "192.168.180.130",
      "AlarmConfigFile": "立库报警配置.csv",
      "AddressParser": "Warehouse",
      "Enabled": true
    },
    {
      "Name": "流水线PLC",
      "IpAddress": "192.168.180.50",
      "AlarmConfigFile": "流水线报警配置.csv",
      "AddressParser": "FlowLine",
      "Enabled": true
    },
    {
      "Name": "其他PLC",
      "IpAddress": "192.168.180.100",
      "AlarmConfigFile": "其他报警配置.csv",
      "AddressParser": "AutoDetect",
      "Enabled": true
    }
  ]
}
```

### 配置说明

- **AddressParser**: 可选字段，指定使用的解析器名称
- 如果不指定，默认使用 `AutoDetect`
- 解析器名称不区分大小写

## 扩展自定义解析器

### 步骤1: 实现接口

创建新的解析器类，实现 `IAddressParser` 接口：

```csharp
using DiskSort.DataCollection.Infrastructure;
using DiskSort.DataCollection.Models;

namespace YourNamespace;

public class CustomAddressParser : IAddressParser
{
    public string Name => "Custom";
    public string Description => "自定义地址格式";

    public SiemensAddress Parse(string customAddress)
    {
        // 实现你的解析逻辑
        // 例如: DBnBit-XXXXX 格式
        
        // 解析地址
        int dbBlock = ...;
        int byteOffset = ...;
        int bitOffset = ...;

        // 验证范围
        ValidateRange(dbBlock, byteOffset, bitOffset);

        return new SiemensAddress
        {
            DbBlock = dbBlock,
            ByteOffset = byteOffset,
            BitOffset = bitOffset,
            OriginalAddress = customAddress
        };
    }

    public bool Validate(string customAddress)
    {
        try
        {
            Parse(customAddress);
            return true;
        }
        catch
        {
            return false;
        }
    }

    public bool TryParse(string customAddress, out SiemensAddress? result)
    {
        result = null;
        try
        {
            result = Parse(customAddress);
            return true;
        }
        catch
        {
            return false;
        }
    }

    private void ValidateRange(int dbBlock, int byteOffset, int bitOffset)
    {
        // 验证范围
        if (dbBlock < 1 || dbBlock > 999)
            throw new ArgumentOutOfRangeException("DB块号超出范围");
        
        if (byteOffset < 0 || byteOffset > 65535)
            throw new ArgumentOutOfRangeException("字节偏移超出范围");
        
        if (bitOffset < 0 || bitOffset > 7)
            throw new ArgumentOutOfRangeException("位偏移超出范围");
    }
}
```

### 步骤2: 注册解析器

在 `AddressParserFactory` 构造函数中注册：

```csharp
public AddressParserFactory([Inject(Name = "AddressParserFactory")] AppLogger logger)
{
    _logger = logger;
    _parsers = new Dictionary<string, IAddressParser>(StringComparer.OrdinalIgnoreCase);

    // 注册内置解析器
    RegisterParser(new AutoDetectAddressParser());
    RegisterParser(new WarehouseAddressParser());
    RegisterParser(new FlowLineAddressParser());
    
    // 注册自定义解析器
    RegisterParser(new CustomAddressParser());

    _logger.Info($"地址解析器工厂初始化完成，已注册 {_parsers.Count} 个解析器");
}
```

### 步骤3: 配置使用

在 `PlcConfig.json` 中指定：

```json
{
  "Name": "自定义PLC",
  "IpAddress": "192.168.180.200",
  "AlarmConfigFile": "自定义报警配置.csv",
  "AddressParser": "Custom",
  "Enabled": true
}
```

## 解析器示例

### 示例1: 十六进制格式解析器

```csharp
public class HexAddressParser : IAddressParser
{
    public string Name => "Hex";
    public string Description => "十六进制地址格式";

    public SiemensAddress Parse(string customAddress)
    {
        // 格式: DBnBit-0x1234AB5
        // 0x1234AB5 = DB块号(12) + 字节偏移(34AB) + 位偏移(5)
        
        var match = Regex.Match(customAddress, @"^DBnBit-0x([0-9A-F]+)$", RegexOptions.IgnoreCase);
        if (!match.Success)
            throw new FormatException("格式无效");

        string hexPart = match.Groups[1].Value;
        
        int bitOffset = Convert.ToInt32(hexPart.Substring(hexPart.Length - 1), 16);
        int byteOffset = Convert.ToInt32(hexPart.Substring(hexPart.Length - 5, 4), 16);
        int dbBlock = Convert.ToInt32(hexPart.Substring(0, hexPart.Length - 5), 16);

        return new SiemensAddress
        {
            DbBlock = dbBlock,
            ByteOffset = byteOffset,
            BitOffset = bitOffset,
            OriginalAddress = customAddress
        };
    }
    
    // ... 实现其他方法
}
```

### 示例2: 点分格式解析器

```csharp
public class DotNotationParser : IAddressParser
{
    public string Name => "DotNotation";
    public string Description => "点分格式 (DB.Byte.Bit)";

    public SiemensAddress Parse(string customAddress)
    {
        // 格式: DB19.10.7
        
        var match = Regex.Match(customAddress, @"^DB(\d+)\.(\d+)\.(\d+)$");
        if (!match.Success)
            throw new FormatException("格式无效");

        int dbBlock = int.Parse(match.Groups[1].Value);
        int byteOffset = int.Parse(match.Groups[2].Value);
        int bitOffset = int.Parse(match.Groups[3].Value);

        return new SiemensAddress
        {
            DbBlock = dbBlock,
            ByteOffset = byteOffset,
            BitOffset = bitOffset,
            OriginalAddress = customAddress
        };
    }
    
    // ... 实现其他方法
}
```

## 最佳实践

### 1. 命名规范

- 解析器名称应简洁明了
- 使用 PascalCase 命名
- 避免使用特殊字符

### 2. 错误处理

- 使用明确的异常类型
- 提供详细的错误信息
- 实现 `TryParse` 方法避免异常

### 3. 验证范围

- DB块号: 1-999
- 字节偏移: 0-65535
- 位偏移: 0-7

### 4. 性能优化

- 使用编译的正则表达式
- 缓存解析结果（如需要）
- 避免重复验证

## 测试

### 单元测试示例

```csharp
[Test]
public void CustomParser_ValidAddress_ShouldParse()
{
    var parser = new CustomAddressParser();
    var result = parser.Parse("DBnBit-XXXXX");
    
    Assert.AreEqual(expectedDb, result.DbBlock);
    Assert.AreEqual(expectedByte, result.ByteOffset);
    Assert.AreEqual(expectedBit, result.BitOffset);
}

[Test]
public void CustomParser_InvalidAddress_ShouldThrow()
{
    var parser = new CustomAddressParser();
    Assert.Throws<FormatException>(() => parser.Parse("Invalid"));
}
```

## 故障排查

### 问题1: 解析器未找到

**症状**: 日志显示 "未找到地址解析器: XXX，使用默认解析器"

**解决**:
1. 检查解析器是否已注册
2. 检查配置中的名称是否正确
3. 检查名称大小写（不区分大小写）

### 问题2: 地址解析失败

**症状**: 日志显示 "地址解析失败"

**解决**:
1. 检查地址格式是否符合解析器要求
2. 检查解析器的正则表达式
3. 启用详细日志查看错误详情

## 总结

通过策略模式和工厂模式的组合：

✅ **开闭原则**: 新增解析器无需修改现有代码  
✅ **灵活配置**: 每个PLC可独立选择解析器  
✅ **易于扩展**: 实现接口即可添加新解析器  
✅ **向后兼容**: 默认使用AutoDetect保持兼容性  
✅ **类型安全**: 编译时检查接口实现  

这种设计使系统能够轻松适应不同PLC厂商和地址格式的需求。
