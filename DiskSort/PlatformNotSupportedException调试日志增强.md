# PlatformNotSupportedException 调试日志增强

## 问题描述
应用启动后出现 `System.PlatformNotSupportedException: Operation is not supported on this platform` 错误。

## 已添加的调试日志

### 1. BasePlcService.Main() 方法
- 记录方法开始和线程ID
- 记录初始状态设置前后
- 记录每次Dispatcher.UIThread.Post调用

### 2. FlowLineViewModel
- 构造函数开始/完成日志
- SubscribeEvents方法详细日志
- 每个Dispatcher.UIThread.Post调用前后的日志
- 线程ID追踪

### 3. PackageMachineViewModel
- 构造函数开始/完成日志
- SubscribeEvents方法详细日志
- 每个Dispatcher.UIThread.Post调用前后的日志
- 线程ID追踪

### 4. ScannerViewModel
- 构造函数开始/完成日志
- SubscribeEvents方法详细日志
- 每个Dispatcher.UIThread.Post调用前后的日志
- 线程ID追踪

### 5. AutoPackageMainViewModel
- 构造函数开始/完成日志
- SubscribeEvents方法详细日志
- 每个Dispatcher.UIThread.Post调用前后的日志
- 线程ID追踪
- 初始化PLC状态的日志

### 6. MainWindow.OnMainWindowOpened
- 事件触发日志和线程ID
- 延迟等待日志
- 服务启动调用日志

### 7. AppCore.StartDeviceServices
- 服务启动前后日志
- 线程ID追踪
- ServiceManager.Start()调用前的日志

## 日志分析要点

运行应用后，查看日志输出，重点关注：

1. **线程ID变化**：确认所有Dispatcher.UIThread.Post调用是否在正确的线程上
2. **异常发生位置**：通过日志时间戳和顺序，定位最后一条成功日志
3. **调用顺序**：
   - MainWindow.Opened事件触发
   - 延迟500ms
   - AppCore.StartDeviceServices()
   - ServiceManager.Start()
   - BasePlcService.Main()开始
   - ViewModel构造函数
   - ViewModel.SubscribeEvents()
   - Dispatcher.UIThread.Post调用

## 可能的问题点

1. **Dispatcher.UIThread未初始化**：在服务启动时UI线程可能还未完全准备好
2. **跨线程访问**：某个地方直接访问了UI属性而没有使用Dispatcher.UIThread.Post
3. **框架内部问题**：BasePlcService基类或ServiceManager可能有跨线程问题
4. **事件订阅时机**：PropertyChanged事件订阅时可能触发了立即更新

## 下一步调试步骤

1. 运行应用，收集完整日志
2. 找到最后一条成功日志，确定异常发生的准确位置
3. 检查该位置的代码，确认是否有未包装的UI访问
4. 如果问题在框架代码中，考虑：
   - 延长MainWindow.Opened的延迟时间
   - 在服务启动前显式初始化Dispatcher.UIThread
   - 修改服务启动顺序
