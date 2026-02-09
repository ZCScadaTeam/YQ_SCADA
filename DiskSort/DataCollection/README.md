# PLC数据采集平台

此目录包含PLC数据采集平台的核心组件。

## 目录结构

- **Config/**: 配置模型和加载器
- **Services/**: 核心服务实现
  - **Communication/**: PLC通信服务
  - **Database/**: 数据库服务
  - **MES/**: MES上传服务
  - **Collectors/**: 数据采集服务
- **Models/**: 数据模型
- **Infrastructure/**: 基础设施组件
  - **AddressParser/**: 地址解析器
  - **StateManager/**: 状态管理器
  - **ConnectionPool/**: 连接池
- **Utils/**: 工具类

## 配置文件

配置文件位于 `Assets/Configs/DataCollection/` 目录：
- `PlcConfig.json`: PLC连接配置
- `MesConfig.json`: MES接口配置
- `DatabaseConfig.json`: 数据库配置
