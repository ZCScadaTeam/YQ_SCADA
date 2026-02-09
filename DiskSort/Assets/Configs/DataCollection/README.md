# 数据采集平台配置文件

此目录包含PLC数据采集平台的所有配置文件。

## 配置文件说明

### PlcConfig.json
PLC连接配置文件，定义所有需要监控的PLC设备。

**配置项说明：**
- `Name`: PLC名称（唯一标识）
- `IpAddress`: PLC的IP地址
- `Port`: PLC通信端口（默认102）
- `PlcType`: PLC型号（S1200, S1500等）
- `Rack`: 机架号（默认0）
- `Slot`: 插槽号（默认1）
- `ScanInterval`: 扫描间隔（毫秒，建议200-500）
- `ReconnectInterval`: 重连间隔（毫秒，建议5000）
- `Timeout`: 通信超时（毫秒，建议3000）
- `AlarmConfigFile`: 报警配置Excel文件路径
- `Enabled`: 是否启用此PLC

**示例：**
```json
{
  "PlcConfigs": [
    {
      "Name": "立库1",
      "IpAddress": "192.168.180.130",
      "Port": 102,
      "PlcType": "S1200",
      "Rack": 0,
      "Slot": 1,
      "ScanInterval": 200,
      "ReconnectInterval": 5000,
      "Timeout": 3000,
      "AlarmConfigFile": "Assets/AlarmConfigs/立库1报警配置.xlsx",
      "Enabled": true
    }
  ]
}
```

### MesConfig.json
MES系统接口配置文件。

**配置项说明：**
- `BaseUrl`: MES服务器基础URL
- `AlarmUploadEndpoint`: 报警上传接口端点
- `StatusUploadEndpoint`: 状态上传接口端点
- `Timeout`: 请求超时（毫秒）
- `MaxRetries`: 最大重试次数
- `RetryDelayMs`: 初始重试延迟（毫秒）
- `MaxRetryDelayMs`: 最大重试延迟（毫秒）
- `Enabled`: 是否启用MES上传

**示例：**
```json
{
  "MesConfig": {
    "BaseUrl": "http://mes-server/api",
    "AlarmUploadEndpoint": "/alarms/upload",
    "StatusUploadEndpoint": "/status/upload",
    "Timeout": 5000,
    "MaxRetries": 3,
    "RetryDelayMs": 1000,
    "MaxRetryDelayMs": 30000,
    "Enabled": true
  }
}
```

### DatabaseConfig.json
数据库配置文件。

**配置项说明：**
- `ConnectionString`: SQLite数据库连接字符串
- `EnableAutoMigration`: 是否启用自动数据库迁移
- `CommandTimeout`: 命令超时（秒）
- `MaxRetries`: 最大重试次数
- `RetryDelayMs`: 重试延迟（毫秒）

**示例：**
```json
{
  "DatabaseConfig": {
    "ConnectionString": "Data Source=DataCollection.db",
    "EnableAutoMigration": true,
    "CommandTimeout": 30,
    "MaxRetries": 3,
    "RetryDelayMs": 500
  }
}
```

## 配置验证

系统启动时会自动验证所有配置文件：
- 检查必填字段是否为空
- 验证数值范围是否合理
- 检查PLC名称是否重复
- 验证文件路径是否存在

如果配置验证失败，系统将拒绝启动并在日志中输出详细错误信息。

## 配置热重载

部分配置支持热重载（无需重启系统）：
- 报警配置Excel文件
- PLC启用/禁用状态

其他配置更改需要重启系统才能生效。

## 日志配置

数据采集平台的日志配置在 `NLog.config` 中：
- 所有数据采集日志写入 `AppData/Logs/DataCollection/` 目录
- 重要事件（连接状态、报警检测）同时写入 `AppData/Logs/Core/` 目录
- 支持DEBUG、INFO、WARN、ERROR四个日志级别
- 日志文件按日期滚动，单个文件超过10MB自动归档

## 注意事项

1. **IP地址配置**：确保PLC的IP地址可达，建议在同一网段
2. **扫描间隔**：不要设置过小（<100ms），可能导致PLC通信压力过大
3. **超时设置**：超时时间应大于扫描间隔，建议至少3000ms
4. **MES接口**：确保MES服务器地址正确，接口可用
5. **数据库路径**：默认在程序根目录，可修改为绝对路径
6. **报警配置文件**：路径相对于程序根目录，确保文件存在

## 故障排查

如果系统无法启动，请检查：
1. 配置文件JSON格式是否正确
2. 必填字段是否都已填写
3. IP地址和端口是否正确
4. 报警配置文件路径是否存在
5. 查看日志文件中的详细错误信息
