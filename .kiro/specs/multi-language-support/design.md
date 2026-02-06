# 多语言切换功能设计文档

## 概述

本设计文档描述了收包机自动化系统的多语言切换功能的技术实现方案。该功能基于Avalonia UI框架，采用资源字典和MVVM模式，实现了支持中文、英文、泰语、马来语的热切换多语言系统。

核心设计理念：
- **集中管理**: 所有翻译资源集中在LocalizationService中管理
- **热更新**: 使用INotifyPropertyChanged实现语言切换时的UI自动更新
- **易扩展**: 通过JSON资源文件和枚举值轻松添加新语言
- **高性能**: 使用字典缓存和延迟加载优化性能
- **类型安全**: 使用强类型的翻译键常量避免拼写错误

## 架构

### 系统架构图

```
┌─────────────────────────────────────────────────────────────┐
│                        UI Layer (XAML)                       │
│  ┌──────────────┐  ┌──────────────┐  ┌──────────────┐      │
│  │ SortMainView │  │ UnifiedMode  │  │ Other Views  │      │
│  │              │  │    View      │  │              │      │
│  └──────┬───────┘  └──────┬───────┘  └──────┬───────┘      │
│         │                 │                 │                │
│         └─────────────────┴─────────────────┘                │
│                           │                                  │
│                  LocalizeExtension                           │
│                  (MarkupExtension)                           │
└───────────────────────────┬─────────────────────────────────┘
                            │
┌───────────────────────────┴─────────────────────────────────┐
│                    ViewModel Layer                           │
│  ┌──────────────────┐  ┌──────────────────┐                │
│  │ SortMainViewModel│  │ Other ViewModels │                │
│  │                  │  │                  │                │
│  └────────┬─────────┘  └────────┬─────────┘                │
│           │                     │                            │
│           └─────────────────────┘                            │
│                     │                                        │
│            LocalizableViewModel                              │
│                (Base Class)                                  │
└─────────────────────┬───────────────────────────────────────┘
                      │
┌─────────────────────┴───────────────────────────────────────┐
│                  Service Layer                               │
│  ┌────────────────────────────────────────────────────┐     │
│  │           LocalizationService                      │     │
│  │  - CurrentLanguage: Language                       │     │
│  │  - GetString(key): string                          │     │
│  │  - SwitchLanguage(language): Task                  │     │
│  │  - LanguageChanged: event                          │     │
│  │  - _resourceCache: Dictionary<Language, Dict>      │     │
│  └────────────────────────────────────────────────────┘     │
│                           │                                  │
│                           ▼                                  │
│  ┌────────────────────────────────────────────────────┐     │
│  │         LanguageConfigManager                      │     │
│  │  - LoadLanguagePreference(): Language              │     │
│  │  - SaveLanguagePreference(language): Task          │     │
│  └────────────────────────────────────────────────────┘     │
└─────────────────────┬───────────────────────────────────────┘
                      │
┌─────────────────────┴───────────────────────────────────────┐
│                  Data Layer                                  │
│  ┌──────────────┐  ┌──────────────┐  ┌──────────────┐      │
│  │  zh-CN.json  │  │  en-US.json  │  │  th-TH.json  │      │
│  └──────────────┘  └──────────────┘  └──────────────┘      │
│  ┌──────────────┐  ┌──────────────────────────────────┐    │
│  │  ms-MY.json  │  │  SystemConfig.json (Language)    │    │
│  └──────────────┘  └──────────────────────────────────┘    │
└─────────────────────────────────────────────────────────────┘
```

### 组件交互流程

**语言切换流程:**
```
User Click → SortMainViewModel.SwitchLanguageCommand
                    ↓
         LocalizationService.SwitchLanguage(newLanguage)
                    ↓
         Load JSON Resource File (with cache)
                    ↓
         Update CurrentLanguage Property
                    ↓
         Trigger LanguageChanged Event
                    ↓
    ┌───────────────┴───────────────┐
    ↓                               ↓
LocalizeExtension            LocalizableViewModel
    ↓                               ↓
Update UI Text              Raise PropertyChanged
    ↓                               ↓
LanguageConfigManager.SavePreference
```

## 组件和接口

### 1. LocalizationService (核心服务)

**职责**: 管理多语言资源、处理语言切换、提供翻译文本查询

```csharp
public class LocalizationService : INotifyPropertyChanged
{
    // 属性
    public Language CurrentLanguage { get; private set; }
    public event PropertyChangedEventHandler? PropertyChanged;
    public event EventHandler<LanguageChangedEventArgs>? LanguageChanged;
    
    // 方法
    public string GetString(string key, params object[] args);
    public Task SwitchLanguageAsync(Language language);
    public bool IsLanguageSupported(Language language);
    
    // 私有方法
    private Dictionary<string, string> LoadResourceFile(Language language);
    private void NotifyLanguageChanged(Language oldLanguage, Language newLanguage);
}
```

**关键实现细节:**
- 使用`Dictionary<Language, Dictionary<string, string>>`缓存已加载的资源
- 支持嵌套键名访问（如"Common.Save"）
- 支持参数化翻译（如"Hello {0}"）
- 线程安全的语言切换

### 2. Language (语言枚举)

```csharp
public enum Language
{
    [Description("zh-CN")]
    [Display(Name = "中文")]
    ChineseSimplified,
    
    [Description("en-US")]
    [Display(Name = "English")]
    English,
    
    [Description("th-TH")]
    [Display(Name = "ไทย")]
    Thai,
    
    [Description("ms-MY")]
    [Display(Name = "Bahasa Melayu")]
    Malay
}
```

### 3. LocalizeExtension (XAML标记扩展)

**职责**: 在XAML中提供多语言文本绑定

```csharp
public class LocalizeExtension : MarkupExtension
{
    public string Key { get; set; }
    
    public override object ProvideValue(IServiceProvider serviceProvider)
    {
        // 创建绑定到LocalizationService的Binding
        var binding = new Binding
        {
            Source = LocalizationService.Instance,
            Path = $"[{Key}]",
            Mode = BindingMode.OneWay
        };
        return binding.ProvideValue(serviceProvider);
    }
}
```

**使用示例:**
```xml
<TextBlock Text="{loc:Localize Key=Navigation.MainPage}" />
<Button Content="{loc:Localize Key=Common.Save}" />
```

### 4. LocalizableViewModel (ViewModel基类)

**职责**: 为ViewModel提供多语言支持的基础功能

```csharp
public abstract class LocalizableViewModel : ViewModelBase
{
    protected readonly LocalizationService _localization;
    
    protected LocalizableViewModel(LocalizationService localization)
    {
        _localization = localization;
        _localization.LanguageChanged += OnLanguageChanged;
    }
    
    protected string GetString(string key, params object[] args)
    {
        return _localization.GetString(key, args);
    }
    
    protected virtual void OnLanguageChanged(object? sender, LanguageChangedEventArgs e)
    {
        // 子类重写此方法以更新需要多语言的属性
    }
    
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _localization.LanguageChanged -= OnLanguageChanged;
        }
        base.Dispose(disposing);
    }
}
```

### 5. LanguageConfigManager (配置管理)

**职责**: 持久化和读取用户的语言偏好

```csharp
public class LanguageConfigManager
{
    private readonly string _configPath;
    
    public Language LoadLanguagePreference()
    {
        // 从SystemConfig.json读取Language字段
        // 如果不存在或无效，返回默认语言（中文）
    }
    
    public async Task SaveLanguagePreferenceAsync(Language language)
    {
        // 更新SystemConfig.json的Language字段
        // 保持其他配置项不变
    }
}
```

### 6. TranslationKeys (翻译键常量)

**职责**: 提供类型安全的翻译键访问

```csharp
public static class TranslationKeys
{
    public static class Common
    {
        public const string Save = "Common.Save";
        public const string Cancel = "Common.Cancel";
        public const string Confirm = "Common.Confirm";
        public const string Delete = "Common.Delete";
    }
    
    public static class Navigation
    {
        public const string MainPage = "Navigation.MainPage";
        public const string ProductConfig = "Navigation.ProductConfig";
        public const string ProductionRecord = "Navigation.ProductionRecord";
        public const string AlarmRecord = "Navigation.AlarmRecord";
        public const string RealtimeLog = "Navigation.RealtimeLog";
        public const string PlcMonitor = "Navigation.PlcMonitor";
        public const string GearConfig = "Navigation.GearConfig";
        public const string SystemConfig = "Navigation.SystemConfig";
        public const string ManualPrint = "Navigation.ManualPrint";
    }
    
    public static class Status
    {
        public const string Connected = "Status.Connected";
        public const string Disconnected = "Status.Disconnected";
        public const string SystemReady = "Status.SystemReady";
        public const string AllDevicesConnected = "Status.AllDevicesConnected";
        public const string DevicesNotConnected = "Status.DevicesNotConnected";
        public const string PartialDevicesConnected = "Status.PartialDevicesConnected";
    }
    
    public static class MesEnvironment
    {
        public const string Production = "MesEnvironment.Production";
        public const string Test = "MesEnvironment.Test";
        public const string SwitchEnvironment = "MesEnvironment.Switch";
    }
}
```

## 数据模型

### 资源文件结构 (JSON)

**文件位置**: `Assets/Localization/{language-code}.json`

**示例: zh-CN.json**
```json
{
  "Common": {
    "Save": "保存",
    "Cancel": "取消",
    "Confirm": "确认",
    "Delete": "删除",
    "Close": "关闭",
    "Yes": "是",
    "No": "否",
    "OK": "确定",
    "Error": "错误",
    "Warning": "警告",
    "Info": "信息",
    "Success": "成功"
  },
  "Navigation": {
    "Title": "收包机自动化系统",
    "MainPage": "主界面",
    "ProductConfig": "产品配方",
    "ProductionRecord": "生产记录",
    "AlarmRecord": "报警记录",
    "RealtimeLog": "实时日志",
    "PlcMonitor": "PLC监控",
    "GearConfig": "档位配置",
    "SystemConfig": "系统配置",
    "Operations": "操作",
    "ManualPrint": "手动打印"
  },
  "Status": {
    "Connected": "已连接",
    "Disconnected": "未连接",
    "SystemReady": "系统就绪",
    "AllDevicesConnected": "所有设备已连接",
    "DevicesNotConnected": "设备未连接",
    "PartialDevicesConnected": "部分设备未连接",
    "AutoPlc": "自动PLC",
    "WeFlowPlc": "分流PLC"
  },
  "MesEnvironment": {
    "Production": "正式环境",
    "Test": "测试环境",
    "Switch": "切换",
    "Label": "MES环境"
  },
  "Language": {
    "Title": "语言",
    "Switch": "切换语言",
    "Chinese": "中文",
    "English": "English",
    "Thai": "ไทย",
    "Malay": "Bahasa Melayu",
    "SwitchSuccess": "语言已切换为 {0}",
    "SwitchFailed": "语言切换失败"
  }
}
```

**示例: en-US.json**
```json
{
  "Common": {
    "Save": "Save",
    "Cancel": "Cancel",
    "Confirm": "Confirm",
    "Delete": "Delete"
  },
  "Navigation": {
    "Title": "Automatic Packaging System",
    "MainPage": "Main",
    "ProductConfig": "Product Config",
    "ProductionRecord": "Production Record",
    "AlarmRecord": "Alarm Record",
    "RealtimeLog": "Realtime Log",
    "PlcMonitor": "PLC Monitor",
    "GearConfig": "Gear Config",
    "SystemConfig": "System Config",
    "Operations": "Operations",
    "ManualPrint": "Manual Print"
  },
  "Status": {
    "Connected": "Connected",
    "Disconnected": "Disconnected",
    "SystemReady": "System Ready",
    "AllDevicesConnected": "All Devices Connected",
    "DevicesNotConnected": "Devices Not Connected",
    "PartialDevicesConnected": "Partial Devices Connected",
    "AutoPlc": "Auto PLC",
    "WeFlowPlc": "Flow PLC"
  },
  "MesEnvironment": {
    "Production": "Production",
    "Test": "Test",
    "Switch": "Switch",
    "Label": "MES Environment"
  },
  "Language": {
    "Title": "Language",
    "Switch": "Switch Language",
    "Chinese": "中文",
    "English": "English",
    "Thai": "ไทย",
    "Malay": "Bahasa Melayu",
    "SwitchSuccess": "Language switched to {0}",
    "SwitchFailed": "Failed to switch language"
  }
}
```

### SystemConfig扩展

在现有的`SystemConfig.json`中添加语言配置字段：

```json
{
  "PlcIp": "192.168.1.3",
  "PlcPort": 502,
  "Language": "zh-CN",
  ...其他配置
}
```

## 正确性属性

*属性是一个特征或行为，应该在系统的所有有效执行中保持为真——本质上是关于系统应该做什么的正式声明。属性作为人类可读规范和机器可验证正确性保证之间的桥梁。*

### 属性 1: 语言切换一致性
*对于任何*支持的语言，当切换到该语言时，所有UI元素和ViewModel中的文本应该立即更新为对应语言的翻译
**验证: 需求 1.2, 3.2, 4.2**

### 属性 2: 资源键后备机制
*对于任何*翻译键查询，如果当前语言的资源文件中不存在该键，系统应该返回键名本身而不是抛出异常
**验证: 需求 1.4, 8.2**

### 属性 3: 配置持久化往返
*对于任何*语言选择，保存到配置文件后再读取应该得到相同的语言值
**验证: 需求 7.1, 7.2**

### 属性 4: 资源文件加载幂等性
*对于任何*语言，多次加载同一语言的资源文件应该得到相同的翻译字典（使用缓存）
**验证: 需求 9.1**

### 属性 5: 事件订阅清理
*对于任何*订阅了LanguageChanged事件的对象，当对象销毁时应该自动取消订阅，避免内存泄漏
**验证: 需求 4.5**

### 属性 6: 翻译键唯一性
*对于任何*资源文件，所有翻译键（包括嵌套键的完整路径）应该是唯一的
**验证: 需求 2.5**

### 属性 7: 语言切换性能
*对于任何*语言切换操作，从调用SwitchLanguage到所有UI更新完成应该在500毫秒内完成
**验证: 需求 9.2**

### 属性 8: 参数化翻译格式正确性
*对于任何*带参数的翻译文本（如"Hello {0}"），传入的参数数量应该与占位符数量匹配，否则应该记录警告
**验证: 需求 8.2**

## 错误处理

### 错误场景和处理策略

1. **资源文件不存在**
   - 检测: 文件IO异常
   - 处理: 记录错误日志，使用默认语言（中文）
   - 用户反馈: 显示警告消息"语言资源加载失败，使用默认语言"

2. **JSON格式错误**
   - 检测: JSON解析异常
   - 处理: 记录详细错误信息（文件路径、行号），使用默认语言
   - 用户反馈: 显示错误对话框"语言资源文件格式错误"

3. **翻译键不存在**
   - 检测: 字典查找返回null
   - 处理: 记录警告日志，返回键名作为后备显示
   - 用户反馈: 无（对用户透明，开发者可通过日志发现）

4. **配置文件损坏**
   - 检测: JSON解析异常或字段缺失
   - 处理: 使用默认语言，不覆盖配置文件
   - 用户反馈: 记录警告日志

5. **语言切换失败**
   - 检测: 资源加载异常
   - 处理: 保持当前语言不变，记录错误
   - 用户反馈: 显示错误消息"语言切换失败，请重试"

6. **并发语言切换**
   - 检测: 使用锁机制检测
   - 处理: 等待前一个切换完成或取消新请求
   - 用户反馈: 无（自动处理）

### 日志级别定义

- **Error**: 资源文件加载失败、JSON解析错误、配置保存失败
- **Warning**: 翻译键不存在、参数数量不匹配、配置文件损坏
- **Info**: 语言切换成功、资源文件加载成功、初始化完成
- **Debug**: 翻译键查询、缓存命中、事件订阅/取消订阅

## 测试策略

### 单元测试

**LocalizationService测试:**
- 测试加载有效的资源文件
- 测试加载不存在的资源文件（错误处理）
- 测试加载格式错误的JSON文件（错误处理）
- 测试GetString方法返回正确的翻译
- 测试GetString方法处理不存在的键（后备机制）
- 测试GetString方法的参数化翻译
- 测试SwitchLanguage触发LanguageChanged事件
- 测试资源缓存机制

**LanguageConfigManager测试:**
- 测试保存语言偏好到配置文件
- 测试从配置文件读取语言偏好
- 测试配置文件不存在时的默认行为
- 测试配置文件损坏时的错误处理

**LocalizeExtension测试:**
- 测试ProvideValue返回正确的Binding对象
- 测试绑定到LocalizationService的正确属性路径

### 集成测试

- 测试完整的语言切换流程（从UI按钮点击到所有文本更新）
- 测试应用启动时加载用户偏好的语言
- 测试多个ViewModel同时响应语言切换事件
- 测试XAML中的LocalizeExtension在语言切换后自动更新

### 属性测试

**属性测试 1: 语言切换一致性**
- 生成随机的语言选择序列
- 验证每次切换后所有绑定的文本都更新为对应语言
- 验证ViewModel中的多语言属性也同步更新

**属性测试 2: 资源键后备机制**
- 生成随机的翻译键（包括不存在的键）
- 验证GetString总是返回非空字符串
- 验证不存在的键返回键名本身

**属性测试 3: 配置持久化往返**
- 生成随机的语言选择
- 保存到配置文件后立即读取
- 验证读取的值与保存的值相同

**属性测试 4: 资源文件加载幂等性**
- 对同一语言多次调用加载方法
- 验证返回的字典内容完全相同
- 验证使用了缓存（通过文件读取次数验证）

### 性能测试

- 测试语言切换的响应时间（目标<500ms）
- 测试大量翻译键查询的性能（目标<1ms per query）
- 测试内存占用（目标<10MB）
- 测试并发语言切换的处理

### 用户验收测试

- 用户能够通过UI按钮切换语言
- 切换后所有可见文本立即更新
- 重启应用后保持用户选择的语言
- 所有四种语言的翻译内容正确且完整

## 实现注意事项

### Avalonia特定考虑

1. **资源字典集成**: 虽然Avalonia支持ResourceDictionary，但我们使用自定义的LocalizationService以获得更好的控制和性能

2. **绑定更新机制**: 使用INotifyPropertyChanged确保UI自动更新，避免手动刷新

3. **MarkupExtension限制**: Avalonia的MarkupExtension实现与WPF略有不同，需要正确处理IServiceProvider

4. **线程安全**: UI更新必须在UI线程执行，使用Dispatcher.UIThread.Post

### 性能优化策略

1. **资源缓存**: 已加载的资源文件保存在内存中，避免重复读取
2. **延迟加载**: 只在需要时加载资源文件，而不是启动时加载所有语言
3. **字典查找**: 使用Dictionary<string, string>确保O(1)查找性能
4. **事件批处理**: 语言切换时批量触发PropertyChanged，而不是逐个属性触发

### 扩展性考虑

1. **添加新语言**: 
   - 在Language枚举中添加新值
   - 创建对应的JSON资源文件
   - 无需修改其他代码

2. **添加新翻译键**:
   - 在TranslationKeys类中添加常量
   - 在所有语言的JSON文件中添加对应条目
   - 在XAML或ViewModel中使用新键

3. **模块化资源**:
   - 支持将资源文件拆分为多个模块（如Common.json, Navigation.json）
   - LocalizationService可以合并多个资源文件

4. **自定义转换器**:
   - 支持注册IValueConverter用于特殊格式化需求
   - 例如日期、数字的本地化格式

### 安全性考虑

1. **输入验证**: 验证从配置文件读取的语言代码是否有效
2. **路径安全**: 确保资源文件路径不能被用户输入操纵
3. **异常处理**: 所有文件IO和JSON解析都包含在try-catch中
4. **默认值**: 始终提供安全的默认值（中文）

## 部署和维护

### 部署清单

- [ ] 创建Assets/Localization目录
- [ ] 添加所有语言的JSON资源文件
- [ ] 更新SystemConfig.json添加Language字段
- [ ] 注册LocalizationService到IOC容器
- [ ] 更新所有ViewModel继承LocalizableViewModel
- [ ] 更新所有XAML文件使用LocalizeExtension
- [ ] 添加语言切换按钮到主界面
- [ ] 运行所有测试确保功能正常

### 维护指南

**添加新翻译文本:**
1. 在TranslationKeys类中添加常量
2. 在所有语言的JSON文件中添加对应条目
3. 在XAML或ViewModel中使用新键
4. 运行测试验证

**添加新语言:**
1. 在Language枚举中添加新值（带Description和Display特性）
2. 创建新的JSON资源文件（如vi-VN.json for Vietnamese）
3. 翻译所有现有的键值对
4. 更新语言切换UI显示新语言选项
5. 运行测试验证

**更新现有翻译:**
1. 直接编辑对应语言的JSON文件
2. 保存文件
3. 重启应用或触发资源重新加载
4. 验证更新是否生效

**性能监控:**
- 定期检查日志中的"翻译键不存在"警告
- 监控语言切换的响应时间
- 检查内存占用是否在合理范围

**故障排查:**
- 检查资源文件是否存在且格式正确
- 验证配置文件中的Language字段值
- 查看日志中的错误和警告信息
- 确认LocalizationService已正确注册到IOC容器
