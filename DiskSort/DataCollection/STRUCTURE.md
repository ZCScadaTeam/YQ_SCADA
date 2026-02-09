# PLC数据采集平台 - 项目结构

## 目录树

```
DiskSort/
├── DataCollection/                          # 数据采集平台根目录
│   ├── Config/                              # 配置模型
│   │   ├── PlcConfig.cs                     # PLC配置模型
│   │   ├── MesConfig.cs                     # MES配置模型
│   │   ├── DatabaseConfig.cs                # 数据库配置模型
│   │   └── DataCollectionConfigLoader.cs    # 配置加载器
│   │
│   ├── Models/                              # 数据模型
│   │   ├── Database/                        # 数据库模型
│   │   │   ├── AlarmRecord.cs
│   │   │   ├── PlcStatusRecord.cs
│   │   │   └── AlarmStateCache.cs
│   │   ├── AlarmDefinition.cs               # 报警定义
│   │   ├── SiemensAddress.cs                # 西门子地址
│   │   ├── AlarmChange.cs                   # 报警变化
│   │   ├── BatchReadRequest.cs              # 批量读取请求
│   │   └── AlarmUploadRequest.cs            # 报警上传请求
│   │
│   ├── Infrastructure/                      # 基础设施组件
│   │   ├── AddressParser/
│   │   │   └── AddressParser.cs             # 地址解析器
│   │   ├── StateManager/
│   │   │   └── StateManager.cs              # 状态管理器
│   │   ├── BatchReadOptimizer/
│   │   │   └── BatchReadOptimizer.cs        # 批量读取优化器
│   │   └── ConnectionPool/
│   │       ├── PlcConnectionPool.cs         # PLC连接池
│   │       └── PlcConnection.cs             # PLC连接
│   │
│   ├── Services/                            # 服务层
│   │   ├── Communication/                   # 通信服务
│   │   │   └── PlcConnectionPool.cs
│   │   ├── Database/                        # 数据库服务
│   │   │   └── DatabaseService.cs
│   │   ├── MES/                             # MES服务
│   │   │   └── MesUploadService.cs
│   │   └── Collectors/                      # 采集服务
│   │       ├── AlarmCollectorService.cs
│   │       ├── StatusCollectorService.cs
│   │       └── PlcDataCollectionService.cs
│   │
│   └── Utils/                               # 工具类
│       └── ErrorRecoveryManager.cs          # 错误恢复管理器
│
└── Assets/
    └── Configs/
        └── DataCollection/                  # 配置文件目录
            ├── PlcConfig.json               # PLC配置
            ├── MesConfig.json               # MES配置
            ├── DatabaseConfig.json          # 数据库配置
            └── README.md                    # 配置说明文档
```

## 配置文件位置

所有配置文件位于：`Assets/Configs/DataCollection/`

- **PlcConfig.json**: 定义10个立库PLC的连接参数
- **MesConfig.json**: 定义MES接口地址和上传参数
- **DatabaseConfig.json**: 定义SQLite数据库连接参数

## 日志文件位置

日志文件位于：`AppData/Logs/`

- **DataCollection/**: 数据采集平台专用日志
- **Core/**: 重要事件日志（连接状态、报警检测）
- **通用日志**: 所有系统日志

## NLog配置

NLog配置文件：`Assets/Configs/NLog.config`

已添加数据采集平台专用日志规则：
- `DiskSortMachine.APP.DataCollection.*`: 所有数据采集组件日志
- `PlcDataCollection`: 主服务日志
- `AlarmCollector`: 报警采集日志
- `MesUpload`: MES上传日志

## 数据库文件

SQLite数据库文件：`DataCollection.db`（程序根目录）

包含三个表：
- **AlarmRecords**: 报警记录
- **PlcStatusRecords**: 设备状态记录
- **AlarmStateCache**: 报警状态缓存

## 报警配置文件

报警配置Excel文件位于：`Assets/AlarmConfigs/`

每个PLC对应一个Excel文件：
- 立库1报警配置.xlsx
- 立库2报警配置.xlsx
- ... (共10个)

## 开发阶段

### 第一阶段（当前）
- ✅ 项目结构搭建
- ✅ 配置文件创建
- ✅ NLog日志配置
- ⏳ 核心组件实现

### 第二阶段
- 数据采集服务实现
- PLC通信和批量读取
- 数据库持久化
- MES上传集成

### 第三阶段
- UI界面开发
- 实时报警显示
- 设备状态监控
- 历史查询功能

## 技术栈

- **.NET 8**: 应用程序框架
- **Avalonia UI**: 跨平台桌面UI框架
- **SqlSugar**: ORM框架
- **NLog**: 日志框架
- **HslCommunication**: PLC通信库
- **System.Threading.Channels**: 异步队列

## 设计原则

1. **异步并发**: 每个PLC独立采集任务
2. **批量优化**: 按DB块批量读取报警
3. **错误隔离**: 单个PLC故障不影响其他
4. **本地优先**: 本地数据库持久化，MES异步上传
5. **可配置**: 所有参数通过配置文件管理
6. **可观测**: 完善的日志记录和监控
