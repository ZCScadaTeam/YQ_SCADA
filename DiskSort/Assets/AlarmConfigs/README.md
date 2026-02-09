# 报警配置文件说明

## 目录结构

```
Assets/AlarmConfigs/
├── README.md                    # 本说明文件
├── 报警配置模板.csv              # CSV格式模板
├── 立库1报警配置.xlsx            # 立库1的Excel配置文件
├── 立库2报警配置.xlsx            # 立库2的Excel配置文件
└── ...                          # 其他PLC的配置文件
```

## 文件格式

### 必需列

| 列名 | 说明 | 示例 |
|------|------|------|
| 地址 | PLC报警地址 | DBnBit-1900000 |
| 描述 | 报警描述信息 | 电机1故障 |

### 可选列

| 列名 | 说明 | 默认值 | 示例 |
|------|------|--------|------|
| 级别 | 报警级别 | 2 | 1=严重, 2=警告, 3=提示 |
| 类别 | 报警类别 | - | 机械故障、传感器故障 |
| 代码 | 报警代码 | - | ALM001 |

## 地址格式

**格式**: `DBnBit-XXYYZZ`

- **XX**: DB块号 (1-999)
- **YY**: 字节偏移 (0-65535，5位数字)
- **ZZ**: 位偏移 (0-7，1位数字)

**示例**:
- `DBnBit-1900000` → `DB19.0.0` (DB19块，第0字节，第0位)
- `DBnBit-1900024` → `DB19.2.4` (DB19块，第2字节，第4位)
- `DBnBit-2501537` → `DB25.153.7` (DB25块，第153字节，第7位)

## 生成Excel配置文件

### 方法1: 使用CSV模板

1. 编辑 `报警配置模板.csv` 文件
2. 运行生成程序：
   ```bash
   dotnet run --project DiskSort/DataCollection/Config/GenerateExcelConfigs.cs
   ```

### 方法2: 手动创建Excel

1. 创建新的Excel文件
2. 第一行设置表头：地址、描述、级别、类别、代码
3. 从第二行开始填写报警数据
4. 保存到 `Assets/AlarmConfigs/` 目录

### 方法3: 使用代码生成

```csharp
using DiskSort.DataCollection.Config;

// 生成单个配置文件
ExcelConfigGenerator.CreateStandardTemplate(
    "Assets/AlarmConfigs/立库1报警配置.xlsx", 
    "立库1"
);

// 批量生成多个配置文件
ExcelConfigGenerator.GenerateMultiplePlcConfigs(
    "Assets/AlarmConfigs",
    "立库1", "立库2", "立库3"
);
```

## 配置文件示例

| 地址 | 描述 | 级别 | 类别 | 代码 |
|------|------|------|------|------|
| DBnBit-1900000 | 电机1故障 | 1 | 机械故障 | ALM001 |
| DBnBit-1900001 | 传感器1异常 | 2 | 传感器故障 | ALM002 |
| DBnBit-1900002 | 温度过高 | 1 | 温度异常 | ALM003 |
| DBnBit-1900003 | 压力异常 | 2 | 压力异常 | ALM004 |
| DBnBit-1900004 | 液位低 | 2 | 液位异常 | ALM005 |

## 使用配置文件

配置文件会在系统启动时自动加载：

```csharp
// 在 PlcConfig.json 中配置
{
  "PlcConfigs": [
    {
      "Name": "立库1",
      "IpAddress": "192.168.180.130",
      "AlarmConfigFile": "Assets/AlarmConfigs/立库1报警配置.xlsx"
    }
  ]
}
```

## 热重载

系统支持配置文件热重载：

1. 修改Excel配置文件
2. 保存文件
3. 系统会自动检测文件变化并重新加载
4. 无需重启应用程序

## 注意事项

1. **地址不能重复**: 同一个PLC的配置文件中，地址必须唯一
2. **描述不能为空**: 每个报警必须有描述信息
3. **级别范围**: 级别必须是1-3之间的整数
4. **文件编码**: 建议使用UTF-8编码保存Excel文件
5. **表头灵活**: 表头名称可以包含关键字即可，如"报警地址"、"Address"都可以

## 故障排查

### 配置文件未加载

- 检查文件路径是否正确
- 检查文件是否存在
- 查看日志文件中的错误信息

### 地址解析失败

- 检查地址格式是否正确
- 确保DB块号、字节偏移、位偏移在有效范围内
- 查看日志中的详细错误信息

### 配置验证失败

- 检查是否有重复地址
- 检查必填字段是否为空
- 检查级别是否在1-3范围内

## 相关文档

- [AlarmConfigLoader使用说明](../../DataCollection/Config/AlarmConfigLoader.README.md)
- [AddressParser使用说明](../../DataCollection/Infrastructure/AddressParser.README.md)
- [数据采集平台快速开始](../../DataCollection/QUICKSTART.md)
