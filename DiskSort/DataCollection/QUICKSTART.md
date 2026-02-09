# PLC数据采集平台 - 快速开始指南

## 项目结构已完成

✅ **任务1: 设置项目结构和核心配置** 已完成

### 已创建的内容

#### 1. 目录结构
```
DiskSort/DataCollection/
├── Config/                    # 配置模型和加载器
├── Models/                    # 数据模型（待实现）
├── Infrastructure/            # 基础设施组件（待实现）
├── Services/                  # 服务层（待实现）
└── Utils/                     # 工具类（待实现）
```

#### 2. 配置文件
```
Assets/Configs/DataCollection/
├── PlcConfig.json            # 10个立库PLC配置
├── MesConfig.json            # MES接口配置
├── DatabaseConfig.json       # SQLite数据库配置
└── README.md                 # 配置说明文档
```

#### 3. 配置模型类
- `PlcConfig.cs`: PLC连接配置模型
- `MesConfig.cs`: MES接口配置模型
- `DatabaseConfig.cs`: 数据库配置模型
- `DataCollectionConfigLoader.cs`: 配置加载器（含验证）

#### 4. NLog日志配置
已更新 `Assets/Configs/NLog.config`，添加：
- 数据采集平台专用日志文件目标
- 按命名空间和服务名称的日志规则
- 日志级别：DEBUG、INFO、WARN、ERROR

### 配置文件说明

#### PlcConfig.json
配置了10个立库PLC（192.168.180.130-139）：
- 扫描间隔：200ms
- 重连间隔：5000ms
- 通信超时：3000ms
- 每个PLC对应一个报警配置Excel文件

#### MesConfig.json
MES接口配置：
- 基础URL：http://mes-server/api
- 报警上传端点：/alarms/upload
- 状态上传端点：/status/upload
- 最大重试次数：3次
- 指数退避重试策略

#### DatabaseConfig.json
SQLite数据库配置：
- 数据库文件：DataCollection.db
- 启用自动迁移
- 命令超时：30秒
- 支持重试机制

### 日志配置

日志文件位置：
- **数据采集日志**: `AppData/Logs/DataCollection/YYMMDD.log.txt`
- **重要事件日志**: `AppData/Logs/Core/{logger}/{logger}-YYMMDD.log.txt`
- **通用日志**: `AppData/Logs/YYMMDD.log.txt`

日志规则：
- 所有 `DiskSortMachine.APP.DataCollection.*` 命名空间的日志写入数据采集日志
- `PlcDataCollection`、`AlarmCollector`、`MesUpload` 服务日志同时写入重要事件日志
- 支持日志文件自动滚动（超过10MB自动归档）

### 配置验证

`DataCollectionConfigLoader` 提供完整的配置验证：

**PLC配置验证：**
- 检查必填字段（名称、IP地址）
- 验证端口号范围（1-65535）
- 验证扫描间隔（>=100ms）
- 验证超时时间（>=1000ms）
- 检查PLC名称重复

**MES配置验证：**
- 检查BaseUrl不为空
- 验证超时时间（>=1000ms）
- 验证重试次数（>=0）

**数据库配置验证：**
- 检查连接字符串不为空
- 验证命令超时（>=1秒）

### 下一步

现在可以开始实现：

**任务2: 实现地址解析器**
- 创建 `AddressParser` 类
- 实现 DBnBit-XXYYZZ → DB.XX.YY.Z 转换
- 支持批量解析和验证

**任务3: 实现报警配置加载器**
- 创建 `AlarmConfigLoader` 类
- 使用EPPlus读取Excel文件
- 解析报警地址、描述、级别、类别

**任务4: 实现数据库模型和服务**
- 创建数据库表模型
- 实现 `DatabaseService`
- 使用SqlSugar进行CRUD操作

### 使用示例

```csharp
// 在Program.cs中注册配置加载器
app.IOC.AddSingleton<DataCollectionConfigLoader>();

// 加载配置
var configLoader = app.IOC.Get<DataCollectionConfigLoader>();
var plcConfig = configLoader.LoadPlcConfig();
var mesConfig = configLoader.LoadMesConfig();
var dbConfig = configLoader.LoadDatabaseConfig();

// 验证配置
var plcValidation = configLoader.ValidatePlcConfig(plcConfig);
if (!plcValidation.IsValid)
{
    var logger = (AppLogger)App.Core.GetLogger("App");
    logger.Error($"PLC配置验证失败: {plcValidation}");
    Environment.Exit(1);
}

// 使用配置
var logger = (AppLogger)App.Core.GetLogger("App");
foreach (var plc in plcConfig.PlcConfigs.Where(p => p.Enabled))
{
    logger.Info($"PLC配置: {plc.Name} @ {plc.IpAddress}");
}
```

### Logger注入方式

数据采集平台的所有服务都使用依赖注入方式获取logger：

```csharp
using INET.Tools;
using ZC.IOC;

public class MyService
{
    private readonly AppLogger _logger;

    public MyService(
        [Inject(Name = "MyService")] AppLogger logger)
    {
        _logger = logger;
    }
}
```

### 文档

- **配置说明**: `Assets/Configs/DataCollection/README.md`
- **项目结构**: `DataCollection/STRUCTURE.md`
- **快速开始**: `DataCollection/QUICKSTART.md` (本文档)
- **服务说明**: `DataCollection/Services/README.md`
- **模型说明**: `DataCollection/Models/README.md`
- **基础设施**: `DataCollection/Infrastructure/README.md`

### 注意事项

1. **配置文件路径**: 所有配置文件路径相对于程序根目录
2. **PLC IP地址**: 确保PLC IP地址可达，建议在同一网段
3. **报警配置文件**: 需要准备Excel格式的报警配置文件
4. **数据库文件**: 首次运行会自动创建SQLite数据库
5. **日志目录**: 日志目录会自动创建

### 故障排查

如果遇到问题：
1. 检查配置文件JSON格式是否正确
2. 查看日志文件中的详细错误信息
3. 验证所有必填字段是否已填写
4. 确认文件路径是否正确
5. 检查网络连接和PLC可达性

## 总结

任务1已成功完成，项目结构和核心配置已就绪。现在可以继续实现后续任务：
- ✅ 任务1: 设置项目结构和核心配置
- ⏳ 任务2: 实现地址解析器
- ⏳ 任务3: 实现报警配置加载器
- ⏳ 任务4: 实现数据库模型和服务
- ... (更多任务)
