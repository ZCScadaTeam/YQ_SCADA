# AlarmConfigLoader 使用说明

## 概述

`AlarmConfigLoader` 用于从Excel文件加载PLC报警配置。支持灵活的表头识别、地址自动解析、配置验证和热重载。

## Excel文件格式要求

### 必需列
- **地址列**: 列名包含"地址"或"Address"
- **描述列**: 列名包含"描述"、"Description"或"说明"

### 可选列
- **级别列**: 列名包含"级别"、"Level"或"等级"（默认值：2）
- **类别列**: 列名包含"类别"、"Category"或"分类"
- **代码列**: 列名包含"代码"、"Code"或"编码"

### 示例表格

| 地址 | 描述 | 级别 | 类别 |
|------|------|------|------|
| DBnBit-1900000 | 电机1故障 | 1 | 机械故障 |
| DBnBit-1900001 | 传感器1异常 | 2 | 传感器故障 |
| DBnBit-1900024 | 通信超时 | 2 | 通信异常 |

## 使用示例

```csharp
// 1. 创建加载器实例
var loader = new AlarmConfigLoader(logger);

// 2. 加载配置
var alarms = await loader.LoadFromExcelAsync("立库1报警配置.xlsx", "立库1");

// 3. 验证配置
var validation = loader.Validate(alarms);
if (!validation.IsValid)
{
    logger.Error($"配置验证失败: {validation}");
}

// 4. 使用配置
foreach (var alarm in alarms)
{
    logger.Info($"报警: {alarm.Description}, 地址: {alarm.ParsedAddress?.FullAddress}");
}

// 5. 热重载
if (loader.IsConfigUpdated("立库1报警配置.xlsx", "立库1"))
{
    var newAlarms = await loader.ReloadAsync("立库1报警配置.xlsx", "立库1");
}
```

## 地址格式

- **输入格式**: `DBnBit-XXYYZZ`
  - XX: DB块号 (1-999)
  - YY: 字节偏移 (0-65535，5位数字)
  - ZZ: 位偏移 (0-7，1位数字)

- **输出格式**: `DB.XX.YY.Z`
  - 例如: `DBnBit-1900000` → `DB19.0.0`
  - 例如: `DBnBit-1900024` → `DB19.2.4`

## 报警级别

- **1**: 严重 (Critical/高)
- **2**: 警告 (Warning/中) - 默认值
- **3**: 提示 (Info/低)

支持数字或文本表示。

## 配置文件位置

默认路径: `Assets/AlarmConfigs/`

可以使用相对路径或绝对路径。

## 错误处理

- 文件不存在: 返回空列表，记录错误日志
- 表头未找到: 返回空列表，记录错误日志
- 行解析失败: 跳过该行，记录警告日志，继续处理其他行
- 地址解析失败: 保留记录但ParsedAddress为null，记录警告日志

## 缓存机制

- 配置加载后自动缓存
- 支持通过`GetCachedConfig()`获取缓存
- 支持通过`IsConfigUpdated()`检查文件更新
- 热重载时自动清除缓存

## 配置验证

验证内容：
- 列表不为空
- 地址不重复
- 必填字段不为空
- 地址解析成功
- 级别在有效范围内(1-3)
