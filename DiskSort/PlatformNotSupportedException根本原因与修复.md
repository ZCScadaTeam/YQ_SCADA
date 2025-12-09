# PlatformNotSupportedException 根本原因与最终修复

## 问题根本原因

通过日志分析发现：

```
251209 16:07:43.665  INFO App: 应用启动完成，等待主窗口初始化...
251209 16:07:43.713  INFO SERV-MG: 服务启动 "@Station3" 正在启动中...
```

**关键发现**：
1. 服务在应用启动时（`OnStarted`事件后）就自动启动了
2. MainWindow.Opened事件的日志完全没有出现
3. 服务启动时，Avalonia的UI线程（Dispatcher.UIThread）还没有完全初始化
4. 当服务中的代码尝试调用`Dispatcher.UIThread.Post()`时，由于Dispatcher还未准备好，抛出`PlatformNotSupportedException`

## 错误的启动流程

### 之前的流程（错误）
```
1. Program.cs: app.Start() 调用
2. AppCore.OnStart事件: 注册服务到ServiceManager
3. 框架自动调用: ServiceManager.Start()  ← 问题在这里！
4. 服务启动: BasePlcService.Main()开始运行
5. 服务尝试访问: Dispatcher.UIThread.Post() ← 此时Dispatcher还未初始化
6. 异常抛出: PlatformNotSupportedException
7. MainWindow.Opened: 永远不会执行到这里
```

### 为什么会自动启动？
框架的`Application<TApp>`基类在`Start()`方法中，会在`OnStarted`事件触发后自动调用`ServiceManager.Start()`，这是框架的默认行为。

## 正确的启动流程

### 修复后的流程（正确）
```
1. Program.cs: app.Start() 调用
2. AppCore.OnStart事件: 跳过服务注册（不添加任何服务）
3. 框架调用: ServiceManager.Start() ← 此时ServiceManager是空的，不会启动任何服务
4. Avalonia初始化: UI线程和Dispatcher完全初始化
5. MainWindow创建: 主窗口显示
6. MainWindow.Opened事件: 触发
7. 延迟500ms: 确保UI完全渲染
8. AppCore.StartDeviceServices(): 手动注册并启动服务
   - 先注册所有服务到ServiceManager
   - 然后调用ServiceManager.Start()
9. 服务启动: BasePlcService.Main()开始运行
10. 服务访问: Dispatcher.UIThread.Post() ← 此时Dispatcher已完全初始化，正常工作
```

## 代码修改

### AppCore.cs 修改

#### 1. OnStart事件 - 不再注册服务
```csharp
Events.OnStart += static (app) =>
{
    // 不要在这里调用AddService，因为框架会自动启动它们
    // 我们将在MainWindow.Opened事件中手动添加和启动服务
    var logger = app.GetLogger("App");
    logger.Info("OnStart事件触发，跳过服务注册（将在MainWindow.Opened中注册）");
    
    return Task.CompletedTask;
};
```

#### 2. StartDeviceServices方法 - 先注册再启动
```csharp
public void StartDeviceServices()
{
    var logger = GetLogger("App");
    try
    {
        logger.Info($"主窗口已加载，开始注册并启动设备服务... 线程ID: {Thread.CurrentThread.ManagedThreadId}");
        
        // 先注册服务到ServiceManager
        logger.Debug("正在注册自动收包机服务到ServiceManager...");
        ServiceManager!
            // 通信服务
            .AddService(IOC.Get<AutoPlcService>())
            .AddService(IOC.Get<WePlcService>())
            .AddService(IOC.Get<RfidService>())
            .AddService(IOC.Get<ScannerService>())
            // 业务服务
            .AddService(IOC.Get<PackageProcessingService>())
            .AddService(IOC.Get<FlowControlService>())
            .AddService(IOC.Get<Station3Service>());
        
        logger.Info("自动收包机服务注册完成");
        
        // 然后启动所有服务
        logger.Debug("调用ServiceManager.Start()");
        ServiceManager.Start();
        logger.Info("设备服务启动完成");
    }
    catch (Exception ex)
    {
        logger.Error(ex, "设备服务启动失败");
        throw;
    }
}
```

### MainWindow.axaml.cs - 保持不变
```csharp
private async void OnMainWindowOpened(object? sender, EventArgs e)
{
    var logger = App.Core.GetLogger("MainWindow");
    try
    {
        logger.Info($"MainWindow.Opened事件触发，线程ID: {Thread.CurrentThread.ManagedThreadId}");
        
        // 延迟一小段时间，确保UI完全渲染
        logger.Debug("延迟500ms等待UI渲染...");
        await Task.Delay(500);
        logger.Debug("延迟完成，准备启动服务");
        
        // 在UI线程上启动服务
        if (App.Core is AppCore appCore)
        {
            logger.Debug("调用AppCore.StartDeviceServices()");
            appCore.StartDeviceServices();
            logger.Info("服务启动调用完成");
        }
    }
    catch (Exception ex)
    {
        logger.Error(ex, "OnMainWindowOpened失败");
    }
}
```

## 预期的日志输出

修复后，应该看到以下日志顺序：

```
[App] Starting app
[App] 配置加载完成: 自动收包机
[App] OnStart事件触发，跳过服务注册（将在MainWindow.Opened中注册）
[App] 应用启动完成，等待主窗口初始化...
[App] 应用启动成功！
[MainWindow] MainWindow.Opened事件触发，线程ID: 1
[MainWindow] 延迟500ms等待UI渲染...
[MainWindow] 延迟完成，准备启动服务
[MainWindow] 调用AppCore.StartDeviceServices()
[App] 主窗口已加载，开始注册并启动设备服务... 线程ID: 1
[App] 正在注册自动收包机服务到ServiceManager...
[App] 自动收包机服务注册完成
[App] 调用ServiceManager.Start()
[SERV-MG] 服务启动 "@AutoPLC" 正在启动中...
[SERV-MG] 服务启动 "@AutoPLC" 启动成功！
[AutoPLC] Main方法开始，线程ID: X
[AutoPLC] 准备设置初始状态
[AutoPLC] 在UI线程设置状态，线程ID: 1  ← 成功！
[AutoPLC] 初始状态设置完成
[App] 设备服务启动完成
[MainWindow] 服务启动调用完成
```

## 关键要点

1. **不要在OnStart事件中注册服务**：框架会自动启动ServiceManager中的所有服务
2. **在MainWindow.Opened中注册和启动**：确保UI线程完全初始化
3. **延迟启动**：给UI一些时间完全渲染（500ms）
4. **在UI线程上调用**：MainWindow.Opened本身就在UI线程上，所以StartDeviceServices也在UI线程上执行
5. **服务内部使用Dispatcher.UIThread.Post**：即使服务在后台线程运行，也能安全更新UI

## 测试验证

运行应用后，应该：
1. ✅ 看到MainWindow.Opened的日志
2. ✅ 服务在MainWindow.Opened之后启动
3. ✅ 所有Dispatcher.UIThread.Post调用成功
4. ✅ 不再出现PlatformNotSupportedException
5. ✅ 主窗口正常显示
6. ✅ 设备连接状态正常更新
