# View和ViewModel注册说明

## 概述

本文档说明三个Tab页面的View和ViewModel在Program.cs中的注册方式。

## 注册方式

使用框架提供的`AddView<TView, TViewModel>()`方法进行注册。

### AddView方法说明

```csharp
void AddView<TView, TViewModel>() where TView : Control where TViewModel : ViewModelBase =>
    app.IOC.AddSingleton<TView>(initializer: (oc, view) =>
    {
        view.DataContext = oc.Get<TViewModel>();
        if (view.DataContext is IInjectView injectView)
            injectView.SetView(view);
    })
    .AddSingleton<TViewModel>(initializer: (oc, vm) => vm.SetBindViewKey(
        oc.GetKeyAndRegistrationInfo(typeof(TView), null, out _)));
```

**功能**：
1. 将View注册为Singleton
2. 将ViewModel注册为Singleton
3. 自动设置View的DataContext为对应的ViewModel
4. 支持IInjectView接口（如果ViewModel实现了该接口）
5. 绑定View和ViewModel的关系

## 已注册的View和ViewModel

### 1. FlowLineView / FlowLineViewModel
- **功能**: 分流线数据Tab
- **依赖**: FlowControlService, Station3Service, WePlcService
- **注册代码**: `AddView<FlowLineView, FlowLineViewModel>();`

### 2. PackageMachineView / PackageMachineViewModel
- **功能**: 收包机Tab
- **依赖**: PackageProcessingService, AutoPlcService, MesPrintService, MesInterceptionService
- **注册代码**: `AddView<PackageMachineView, PackageMachineViewModel>();`

### 3. ScannerView / ScannerViewModel
- **功能**: 扫码枪Tab
- **依赖**: PackageProcessingService, ScannerService
- **注册代码**: `AddView<ScannerView, ScannerViewModel>();`

### 4. UnifiedModeView / UnifiedModeViewModel
- **功能**: 统一模式容器，管理三个Tab
- **依赖**: FlowLineViewModel, PackageMachineViewModel, ScannerViewModel
- **注册代码**: `AddView<UnifiedModeView, UnifiedModeViewModel>();`

## 注册顺序

**重要**: 必须按照依赖关系的顺序注册！

```csharp
// 1. 先注册三个Tab的View和ViewModel（UnifiedModeViewModel的依赖）
AddView<FlowLineView, FlowLineViewModel>();
AddView<PackageMachineView, PackageMachineViewModel>();
AddView<ScannerView, ScannerViewModel>();

// 2. 再注册UnifiedModeView和UnifiedModeViewModel
AddView<UnifiedModeView, UnifiedModeViewModel>();
```

**原因**: 
- `UnifiedModeViewModel`的构造函数需要三个ViewModel作为参数
- IOC容器在创建`UnifiedModeViewModel`时会自动注入这三个ViewModel
- 如果三个ViewModel还没注册，IOC容器会抛出异常

## 依赖注入流程

### 1. 服务注册阶段
```
通信服务 → MES服务 → 业务服务 → ViewModels → Views
```

### 2. ViewModel创建阶段
```
FlowLineViewModel创建
  ↓ 注入 FlowControlService, Station3Service, WePlcService
  
PackageMachineViewModel创建
  ↓ 注入 PackageProcessingService, AutoPlcService, MesPrintService, MesInterceptionService
  
ScannerViewModel创建
  ↓ 注入 PackageProcessingService, ScannerService
  
UnifiedModeViewModel创建
  ↓ 注入 FlowLineViewModel, PackageMachineViewModel, ScannerViewModel
```

### 3. View创建阶段
```
FlowLineView创建
  ↓ DataContext = FlowLineViewModel
  
PackageMachineView创建
  ↓ DataContext = PackageMachineViewModel
  
ScannerView创建
  ↓ DataContext = ScannerViewModel
  
UnifiedModeView创建
  ↓ DataContext = UnifiedModeViewModel
```

## 生命周期

所有View和ViewModel都注册为**Singleton**（单例）：
- 在应用程序启动时创建
- 在整个应用程序生命周期内保持同一个实例
- 在应用程序关闭时销毁

**优点**：
- 保持状态（统计数据、记录等）
- 避免重复创建和销毁
- 提高性能

**注意事项**：
- 需要妥善管理事件订阅和取消订阅
- 避免内存泄漏
- 注意线程安全

## 事件管理

### 订阅时机
ViewModels在构造函数中订阅服务事件：

```csharp
public FlowLineViewModel(
    FlowControlService flowControl,
    Station3Service station3,
    WePlcService wePlcService)
{
    _flowControl = flowControl;
    _station3 = station3;
    _wePlcService = wePlcService;
    
    SubscribeEvents(); // 订阅事件
    Initialize();
}
```

### 取消订阅
UnifiedModeViewModel在Tab切换时管理事件订阅：

```csharp
private void UpdateEventSubscriptions(int oldIndex, int newIndex)
{
    // 取消旧Tab的事件订阅
    switch (oldIndex)
    {
        case 0: FlowLineViewModel?.UnsubscribeEvents(); break;
        case 1: PackageMachineViewModel?.UnsubscribeEvents(); break;
        case 2: ScannerViewModel?.UnsubscribeEvents(); break;
    }
}
```

## 验证方法

### 1. 编译验证
```bash
dotnet build
```
应该没有编译错误。

### 2. 运行验证
启动应用程序，检查：
- [ ] 主界面正常显示
- [ ] 三个Tab可以正常切换
- [ ] 每个Tab的数据正常显示
- [ ] 事件订阅正常工作
- [ ] 没有异常抛出

### 3. 依赖注入验证
在ViewModel构造函数中设置断点，验证：
- [ ] 所有依赖服务都正确注入
- [ ] 没有null引用
- [ ] 创建顺序正确

## 常见问题

### Q1: IOC容器抛出"无法解析类型"异常
**原因**: 依赖的服务或ViewModel还没注册
**解决**: 检查注册顺序，确保依赖项先注册

### Q2: ViewModel的依赖服务为null
**原因**: 服务没有注册或注册顺序错误
**解决**: 检查Program.cs中的服务注册

### Q3: View的DataContext为null
**原因**: ViewModel没有正确注册或AddView方法有问题
**解决**: 检查AddView方法的实现和ViewModel注册

### Q4: 事件没有触发
**原因**: 事件订阅失败或服务没有启动
**解决**: 
1. 检查SubscribeEvents方法
2. 检查服务是否添加到ServiceManager
3. 检查服务是否已启动

## 扩展建议

### 添加新的Tab
如果需要添加新的Tab：

1. **创建ViewModel**
```csharp
public class NewTabViewModel : ViewModelBase
{
    public NewTabViewModel(/* 依赖注入 */)
    {
        SubscribeEvents();
        Initialize();
    }
}
```

2. **创建View**
```xml
<UserControl x:Class="...NewTabView"
             x:DataType="...NewTabViewModel">
    <!-- UI内容 -->
</UserControl>
```

3. **注册View和ViewModel**
```csharp
// 在UnifiedModeViewModel之前注册
AddView<NewTabView, NewTabViewModel>();
```

4. **更新UnifiedModeViewModel**
```csharp
public UnifiedModeViewModel(
    FlowLineViewModel flowLineViewModel,
    PackageMachineViewModel packageMachineViewModel,
    ScannerViewModel scannerViewModel,
    NewTabViewModel newTabViewModel) // 添加新参数
{
    // ...
}
```

5. **更新UnifiedModeView**
```xml
<TabItem Header="新Tab">
    <local:NewTabView DataContext="{Binding NewTabViewModel}" />
</TabItem>
```

## 相关文档

- `快速开始指南.md` - 快速开始指南
- `UI层实现总结.md` - UI层实现总结
- `UI层服务注册说明.md` - UI层服务注册说明
- `Program集成说明.md` - Program.cs集成说明

## 版本信息

- 版本：v1.0
- 日期：2024-12-09
- 状态：已完成
