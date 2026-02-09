# 数据采集服务

此目录包含数据采集平台的核心服务实现。

## 目录结构

- **Communication/**: PLC通信相关服务
  - PlcConnectionPool: PLC连接池管理
  - PlcConnection: 单个PLC连接封装

- **Database/**: 数据库访问服务
  - DatabaseService: 数据库CRUD操作
  - 报警记录、状态记录的持久化

- **MES/**: MES系统集成服务
  - MesUploadService: 异步上传队列处理
  - 报警和状态数据上传

- **Collectors/**: 数据采集服务
  - AlarmCollectorService: 报警数据采集
  - StatusCollectorService: 设备状态采集
  - PlcDataCollectionService: 主协调服务

## 服务依赖关系

```
PlcDataCollectionService (主服务)
├── PlcConnectionPool (连接管理)
├── AlarmCollectorService (报警采集)
│   ├── BatchReadOptimizer (批量读取优化)
│   ├── StateManager (状态管理)
│   └── DatabaseService (数据持久化)
├── StatusCollectorService (状态采集)
│   └── DatabaseService
└── MesUploadService (MES上传)
    └── DatabaseService
```

## 服务生命周期

所有服务继承自 `BackgroundService`，由.NET依赖注入容器管理生命周期：
1. 系统启动时自动启动所有服务
2. 服务在后台独立运行
3. 系统关闭时优雅停止所有服务
