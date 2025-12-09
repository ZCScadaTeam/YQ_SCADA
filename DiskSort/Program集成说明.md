# Program.cs 集成说明

## 概述

本文档说明Program.cs中已完成的自动收包机服务集成。

## 已完成的集成

### 1. 配置加载

#### 配置文件
- `Assets/Configs/AutoPackageConfig.json` - 自动收包机配置文件
- 包含所有PLC、RFID、扫码器、MES的配置

#### 配置加载器
- `Config/ConfigLoader.cs` - 配置加载辅助类
- 支持从JSON文件加载配置
- 支持合并系统配置
- 提供默认配置

#### 加载流程
```csharp
// 1. 从JSON文件加载配置
var configPath = $"{Environment.CurrentDirectory}/Assets/Configs/AutoPackageConfig.json";
var autoPackageConfig = ConfigLoader.LoadFromFile(configPath);

// 2. 加载系统配置
SystemConfigModel systemConfigModel = SystemConfigManager.Load();
Global.CurSystemConfig = systemConfigModel;

// 3. 合并系统配置（PLC地址等）
ConfigLoader.MergeSystemConfig(autoPackageConfig, systemConfigModel);
```

### 2. IOC容器注册

#### 配置注册
```csharp
app.IOC.AddSingleton(autoPackageConfig)
    .AddAliasMap<AutoPackageAppConfig, AppConfig>()
    .AddAliasMap<AutoPackageAppConfig, IAppConfigBase>()
    .AddAliasMap<AutoPackageAppConfig, OPStationAppConfigBase>();
```

#### Logger注册
框架自动管理Logger，无需手动注册。服务通过`[Inject(Name = "@LoggerName")]`注解自动获取对应的Logger实例。

#### 通信服务注册
```csharp
app.IOC.AddSingleton<DiskSortMachine.APP.Services.Communication.AutoPlcService>();
app.IOC.AddSingleton<DiskSortMachine.APP.Services.Communication.WePlcService>();
app.IOC.AddSingleton<DiskSortMachine.APP.Services.Communication.RfidService>();
app.IOC.AddSingleton<DiskSortMachine.APP.Services.Communication.ScannerService>();
```

#### MES服务注册
```csharp
app.IOC.AddSingleton<DiskSortMachine.APP.Serives.MES.MesPrintService>();
app.IOC.AddSingleton<DiskSortMachine.APP.Serives.MES.MesInterceptionService>();
```

#### 业务服务注册
```csharp
app.IOC.AddSingleton<DiskSortMachine.APP.Services.Business.GearMappingService>();
app.IOC.AddSingleton<DiskSortMachine.APP.Serives.Business.PackageProcessingService>();
app.IOC.AddSingleton<DiskSortMachine.APP.Serives.Business.FlowControlService>();
app.IOC.AddSingleton<DiskSortMachine.APP.Serives.Business.Station3Service>();
```

### 3. View和ViewModel注册

#### 三个Tab的View注册
```csharp
AddView<FlowLineView, FlowLineViewModel>();
AddView<PackageMachineView, PackageMachineViewModel>();
AddView<ScannerView, ScannerViewModel>();
```

#### 统一模式View注册
```csharp
AddView<UnifiedModeView, UnifiedModeViewModel>();
```

### 4. Using语句

已添加必要的using语句：
```csharp
using FlowLineView = DiskSortMachine.APP.Views.AA_Main.FlowLineView;
using FlowLineViewModel = DiskSortMachine.APP.Views.AA_Main.FlowLineViewModel;
using PackageMachineView = DiskSortMachine.APP.Views.AA_Main.PackageMachineView;
using PackageMachineViewModel = DiskSortMachine.APP.Views.AA_Main.PackageMachineViewModel;
using ScannerView = DiskSortMachine.APP.Views.AA_Main.ScannerView;
using ScannerViewModel = DiskSortMachine.APP.Views.AA_Main.ScannerViewModel;
```

## 待完成的工作

### 1. 服务启动

需要将新服务添加到ServiceManager：

```csharp
// 在app.Start()之前添加
Core.ServiceManager!
    // 通信服务
    .AddService(app.IOC.Get<DiskSortMachine.APP.Services.Communication.AutoPlcService>())
    .AddService(app.IOC.Get<DiskSortMachine.APP.Services.Communication.WePlcService>())
    .AddService(app.IOC.Get<DiskSortMachine.APP.Services.Communication.RfidService>())
    .AddService(app.IOC.Get<DiskSortMachine.APP.Services.Communication.ScannerService>())
    
    // 业务服务
    .AddService(app.IOC.Get<DiskSortMachine.APP.Serives.Business.PackageProcessingService>())
    .AddService(app.IOC.Get<DiskSortMachine.APP.Serives.Business.FlowControlService>())
    .AddService(app.IOC.Get<DiskSortMachine.APP.Serives.Business.Station3Service>());
```

**位置**：在`(await app.Initialize()).Unwrap("App初始化失败！");`之后，`_ = app.Start()`之前。

### 2. 配置文件调整

根据实际环境修改`Assets/Configs/AutoPackageConfig.json`：
- PLC IP地址和端口
- RFID IP地址和端口
- 扫码器IP地址和端口
- MES API地址

### 3. 测试验证

1. **配置加载测试**
   - 验证配置文件是否正确加载
   - 检查日志输出

2. **服务启动测试**
   - 验证所有服务是否正常启动
   - 检查PLC连接状态
   - 检查RFID连接状态
   - 检查扫码器连接状态

3. **UI测试**
   - 打开主界面
   - 切换三个Tab
   - 验证数据显示
   - 验证实时更新

## 配置文件说明

### AutoPackageConfig.json 结构

```json
{
  "OPName": "自动收包机",
  "PlcAddress": "192.168.1.3",
  "PlcPort": 502,
  "PlcType": "SiemensS7_1200",
  
  "AutoPlc": {
    "Name": "自动收包机PLC",
    "IpAddress": "192.168.1.3",
    "Port": 502,
    "PlcType": "SiemensS7_1200",
    "HeartbeatInterval": 1400
  },
  
  "WePlc": {
    "Name": "WE包装线PLC",
    "IpAddress": "192.168.1.4",
    "Port": 502,
    "PlcType": "SiemensS7_1200"
  },
  
  "Rfid1": {
    "IpAddress": "192.168.1.110",
    "Port": 502,
    "SlaveId": 1
  },
  
  "Rfid2": {
    "IpAddress": "192.168.1.111",
    "Port": 502,
    "SlaveId": 1
  },
  
  "Scanner": {
    "IpAddress": "192.168.1.120",
    "Port": 51236,
    "RetryCount": 3
  },
  
  "Mes": {
    "BaseUrl": "http://10.187.40.38:8022/maxwell-mes-wms",
    "Timeout": 30000
  },
  
  "Processing": {
    "MinProcessInterval": 1000,
    "MaxQueueSize": 120
  }
}
```

### 配置项说明

#### AutoPlc / WePlc
- `Name`: PLC名称
- `IpAddress`: PLC IP地址
- `Port`: PLC端口（S7通常是102，Modbus通常是502）
- `PlcType`: PLC类型（SiemensS7_1200, SiemensS7_1500, ModbusTcp等）
- `HeartbeatInterval`: 心跳间隔（毫秒）

#### Rfid1 / Rfid2
- `IpAddress`: RFID读写器IP地址
- `Port`: Modbus TCP端口（通常是502）
- `SlaveId`: Modbus从站ID
- `Timeout`: 超时时间（毫秒）

#### Scanner
- `IpAddress`: 扫码器IP地址
- `Port`: 扫码器端口（德利捷通常是51236）
- `RetryCount`: 重试次数
- `RetryDelay`: 重试延迟（毫秒）
- `Timeout`: 超时时间（毫秒）

#### Mes
- `BaseUrl`: MES API基础URL
- `Timeout`: 请求超时时间（毫秒）
- `RetryCount`: 重试次数
- `RetryDelay`: 重试延迟（毫秒）

#### Processing
- `MinProcessInterval`: 最小处理间隔（毫秒）
- `MaxQueueSize`: 最大队列大小
- `MaxRecordCount`: 最大记录数
- `ScanRetryCount`: 扫码重试次数
- `ScanRetryDelay`: 扫码重试延迟（毫秒）

## 故障排查

### 问题1: 配置文件加载失败
**症状**: 启动时提示"配置文件不存在"或"加载配置文件失败"
**解决**:
1. 检查配置文件路径是否正确
2. 检查JSON格式是否正确
3. 查看日志输出的详细错误信息

### 问题2: 服务注册失败
**症状**: 启动时抛出IOC相关异常
**解决**:
1. 检查所有依赖服务是否已注册
2. 检查Logger是否正确注册
3. 检查配置是否正确注册

### 问题3: PLC连接失败
**症状**: PLC状态显示"未连接"
**解决**:
1. 检查PLC IP地址和端口配置
2. 检查网络连接
3. 检查PLC类型配置是否正确
4. 查看PLC服务日志

### 问题4: UI不显示数据
**症状**: 界面打开但没有数据
**解决**:
1. 检查服务是否已启动
2. 检查事件订阅是否正确
3. 查看ViewModel日志
4. 使用断点调试事件处理方法

## 性能优化建议

1. **配置缓存**: 配置加载后缓存，避免重复读取文件
2. **连接池**: 对于频繁的网络连接，考虑使用连接池
3. **异步处理**: 所有IO操作使用异步方法
4. **日志级别**: 生产环境使用Info级别，开发环境使用Debug级别

## 安全建议

1. **配置加密**: 敏感配置（如MES API密钥）应加密存储
2. **权限控制**: 配置文件应设置适当的文件权限
3. **输入验证**: 加载配置时验证所有输入值
4. **错误处理**: 妥善处理所有异常，避免泄露敏感信息

## 相关文档

- `快速开始指南.md` - UI层快速开始
- `UI层服务注册说明.md` - UI层服务注册详细说明
- `UI层实现总结.md` - UI层实现总结
- `业务服务说明.md` - 业务服务详细文档
- `README_PLC抽象层说明.md` - PLC抽象层文档

## 版本信息

- 版本：v1.0
- 日期：2024-12-09
- 状态：集成完成，待测试
