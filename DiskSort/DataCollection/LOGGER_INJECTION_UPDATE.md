# Logger注入方式更新说明

## 更新日期
2024-XX-XX

## 更新原因
按照项目现有代码规范，统一使用依赖注入方式获取Logger实例。

## 更新内容

### 1. 配置加载器更新

**之前的方式：**
```csharp
public DataCollectionConfigLoader()
{
    _logger = (AppLogger)App.Core.GetLogger("DataCollectionConfigLoader");
    _configBasePath = Path.Combine(Environment.CurrentDirectory, "Assets", "Configs", "DataCollection");
}
```

**更新后的方式：**
```csharp
using ZC.IOC;

public DataCollectionConfigLoader(
    [Inject(Name = "DataCollectionConfigLoader")] AppLogger logger)
{
    _logger = logger;
    _configBasePath = Path.Combine(Environment.CurrentDirectory, "Assets", "Configs", "DataCollection");
}
```

### 2. 关键变化

1. **添加using语句**
   ```csharp
   using ZC.IOC;
   ```

2. **构造函数参数**
   - 添加logger参数
   - 使用`[Inject(Name = "LoggerName")]`特性标注

3. **Logger初始化**
   - 从构造函数参数直接赋值
   - 不再调用`App.Core.GetLogger()`

### 3. 优势

✅ **符合依赖注入原则**
- 依赖通过构造函数注入
- 便于单元测试（可以mock logger）

✅ **与项目代码一致**
- 所有服务都使用相同的注入方式
- 代码风格统一

✅ **IOC容器管理**
- Logger生命周期由IOC容器管理
- 自动处理依赖关系

### 4. 项目中的其他示例

**服务类示例：**
```csharp
public class AlarmService
{
    public AlarmService(
        ISqlSugarClient dbClient,
        [Inject(Name = "AlarmService")] AppLogger logger)
    {
        _logger = logger;
        _dbClient = dbClient;
    }
}
```

**ViewModel示例：**
```csharp
public class SortMainViewModel
{
    public SortMainViewModel(
        [Inject(Name = "主界面框架")] AppLogger logger,
        LocalizationService localizationService)
    {
        _logger = logger;
        _localizationService = localizationService;
    }
}
```

**业务服务示例：**
```csharp
public class FlowControlService
{
    public FlowControlService(
        [Inject(Name = "@FlowControl")] AppLogger logger,
        WePlcService wePlcService)
    {
        _logger = logger;
        _wePlcService = wePlcService;
    }
}
```

### 5. Logger命名规范

根据项目现有代码，Logger名称有以下几种模式：

1. **类名**：`"AlarmService"`, `"ProductService"`
2. **功能描述**：`"主界面框架"`, `"主界面"`
3. **带@前缀**：`"@FlowControl"`, `"@Scanner"`, `"@RFID"`
4. **特殊标记**：`"@SERV-M.UI"`, `Global.UserLogName`

**数据采集平台建议命名：**
- 配置加载器：`"DataCollectionConfigLoader"`
- 主服务：`"PlcDataCollection"`
- 报警采集：`"AlarmCollector"` 或 `"@AlarmCollector"`
- MES上传：`"MesUpload"` 或 `"@MesUpload"`
- 状态采集：`"StatusCollector"` 或 `"@StatusCollector"`

### 6. 文档更新

已更新以下文档以反映新的注入方式：

1. ✅ `DataCollectionConfigLoader.cs` - 代码实现
2. ✅ `LOGGING_GUIDE.md` - 日志使用指南
3. ✅ `QUICKSTART.md` - 快速开始指南
4. ✅ `TASK1_COMPLETION_SUMMARY.md` - 任务完成总结
5. ✅ `CHANGELOG.md` - 更新日志
6. ✅ `LOGGER_INJECTION_UPDATE.md` - 本文档

### 7. 后续任务注意事项

在实现后续任务时，所有服务类都应该使用依赖注入方式获取Logger：

```csharp
using INET.Tools;
using ZC.IOC;

public class YourService
{
    private readonly AppLogger _logger;

    public YourService(
        [Inject(Name = "YourService")] AppLogger logger,
        // 其他依赖...
        )
    {
        _logger = logger;
        // 初始化其他依赖...
    }
}
```

### 8. 注册服务

在`Program.cs`中注册服务时，IOC容器会自动处理Logger注入：

```csharp
// 注册服务
app.IOC.AddSingleton<DataCollectionConfigLoader>();

// IOC容器会自动：
// 1. 查找构造函数参数
// 2. 根据[Inject(Name = "DataCollectionConfigLoader")]特性
// 3. 调用LogFactory.GetLogger<AppLogger>("DataCollectionConfigLoader")
// 4. 注入到构造函数
```

## 总结

✅ 配置加载器已更新为使用依赖注入方式获取Logger  
✅ 与项目现有代码风格保持一致  
✅ 所有相关文档已同步更新  
✅ 为后续任务提供了清晰的示例和规范  

这种方式更符合依赖注入原则，便于测试和维护，是项目推荐的标准做法。
