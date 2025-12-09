# UI层服务注册说明

## 概述
本文档说明如何在IOC容器中注册新创建的UI层ViewModels。

## 需要注册的ViewModels

### 1. FlowLineViewModel
分流线数据Tab的ViewModel，显示分流记录和统计信息。

### 2. PackageMachineViewModel
收包机Tab的ViewModel，显示包裹处理和MES交互信息。

### 3. ScannerViewModel
扫码枪Tab的ViewModel，显示扫码记录和统计信息。

## 服务注册示例

在Program.cs或服务注册文件中添加以下注册代码：

```csharp
using DiskSortMachine.APP.Views.AA_Main;

// 注册三个Tab的ViewModels
services.AddSingleton<FlowLineViewModel>();
services.AddSingleton<PackageMachineViewModel>();
services.AddSingleton<ScannerViewModel>();

// UnifiedModeViewModel会自动注入这三个ViewModels
services.AddSingleton<UnifiedModeViewModel>();
```

## 依赖关系

### FlowLineViewModel 依赖:
- `AppLogger` (Name = "@FlowLine")
- `FlowControlService`
- `Station3Service`
- `WePlcService`

### PackageMachineViewModel 依赖:
- `AppLogger` (Name = "@PackageMachine")
- `PackageProcessingService`
- `AutoPlcService`
- `MesPrintService`
- `MesInterceptionService`

### ScannerViewModel 依赖:
- `AppLogger` (Name = "@Scanner")
- `PackageProcessingService`
- `ScannerService`

### UnifiedModeViewModel 依赖:
- `FlowLineViewModel`
- `PackageMachineViewModel`
- `ScannerViewModel`

## Logger注册示例

需要为每个ViewModel注册对应的Logger：

```csharp
// 注册Logger
services.AddSingleton(sp => 
{
    var loggerFactory = sp.GetRequiredService<ILoggerFactory>();
    return new AppLogger(loggerFactory, "@FlowLine");
}).Named<AppLogger>("@FlowLine");

services.AddSingleton(sp => 
{
    var loggerFactory = sp.GetRequiredService<ILoggerFactory>();
    return new AppLogger(loggerFactory, "@PackageMachine");
}).Named<AppLogger>("@PackageMachine");

services.AddSingleton(sp => 
{
    var loggerFactory = sp.GetRequiredService<ILoggerFactory>();
    return new AppLogger(loggerFactory, "@Scanner");
}).Named<AppLogger>("@Scanner");
```

## 完整注册顺序

1. 先注册所有基础服务（PLC、RFID、Scanner、MES等）
2. 再注册业务服务（PackageProcessing、FlowControl、Station3等）
3. 然后注册Logger
4. 最后注册ViewModels

```csharp
// 1. 基础通信服务
services.AddSingleton<AutoPlcService>();
services.AddSingleton<WePlcService>();
services.AddSingleton<RfidService>();
services.AddSingleton<ScannerService>();

// 2. 业务服务
services.AddSingleton<PackageProcessingService>();
services.AddSingleton<FlowControlService>();
services.AddSingleton<Station3Service>();
services.AddSingleton<GearMappingService>();

// 3. MES服务
services.AddSingleton<MesPrintService>();
services.AddSingleton<MesInterceptionService>();

// 4. Logger
services.AddSingleton<AppLogger>(sp => 
    new AppLogger(sp.GetRequiredService<ILoggerFactory>(), "@FlowLine"))
    .Named<AppLogger>("@FlowLine");
services.AddSingleton<AppLogger>(sp => 
    new AppLogger(sp.GetRequiredService<ILoggerFactory>(), "@PackageMachine"))
    .Named<AppLogger>("@PackageMachine");
services.AddSingleton<AppLogger>(sp => 
    new AppLogger(sp.GetRequiredService<ILoggerFactory>(), "@Scanner"))
    .Named<AppLogger>("@Scanner");

// 5. ViewModels
services.AddSingleton<FlowLineViewModel>();
services.AddSingleton<PackageMachineViewModel>();
services.AddSingleton<ScannerViewModel>();
services.AddSingleton<UnifiedModeViewModel>();
```

## 注意事项

1. **生命周期**: 所有ViewModels使用Singleton生命周期，因为它们需要在整个应用程序生命周期内保持状态。

2. **事件订阅**: ViewModels在构造函数中自动订阅所需的事件，不需要手动管理。

3. **事件取消订阅**: UnifiedModeViewModel会在Tab切换时调用`UnsubscribeEvents()`方法，避免重复处理事件。

4. **Logger命名**: 每个ViewModel使用不同的Logger名称，便于日志追踪和调试。

5. **依赖注入顺序**: 确保所有依赖的服务在ViewModel之前注册。
