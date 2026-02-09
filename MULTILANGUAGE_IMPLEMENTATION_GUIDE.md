# Avalonia 多语言实现完整指南

> 本文档基于实际项目经验，提供了一套完整的 Avalonia 应用多语言实现方案，包含所有关键步骤、最佳实践和常见问题解决方案。

## 📋 目录

1. [架构概览](#架构概览)
2. [核心组件](#核心组件)
3. [实现步骤](#实现步骤)
4. [XAML 绑定](#xaml-绑定)
5. [ViewModel 集成](#viewmodel-集成)
6. [常见问题与解决方案](#常见问题与解决方案)
7. [最佳实践](#最佳实践)
8. [完整示例](#完整示例)

---

## 🏗️ 架构概览

### 系统架构

```
┌─────────────────────────────────────────────────────────┐
│                    Avalonia Application                  │
├─────────────────────────────────────────────────────────┤
│  XAML Views                                             │
│  └─ {loc:Localize Key='...'} ──┐                       │
│                                  │                       │
│  ViewModels                      │                       │
│  └─ GetString(key) ─────────────┼──────────────────┐   │
│                                  │                   │   │
│  ┌──────────────────────────────▼───────────────────▼─┐ │
│  │         LocalizationService (Singleton)            │ │
│  │  - CurrentLanguage                                 │ │
│  │  - GetString(key)                                  │ │
│  │  - SwitchLanguageAsync()                           │ │
│  │  - LanguageChanged Event                           │ │
│  └────────────────────────────────────────────────────┘ │
│                          │                               │
│  ┌──────────────────────▼───────────────────────────┐   │
│  │      Resource Files (JSON)                       │   │
│  │  - zh-CN.json                                    │   │
│  │  - en-US.json                                    │   │
│  │  - th-TH.json                                    │   │
│  │  - ms-MY.json                                    │   │
│  └──────────────────────────────────────────────────┘   │
└─────────────────────────────────────────────────────────┘
```

### 关键特性

- ✅ **实时切换**: 无需重启应用，语言立即生效
- ✅ **类型安全**: 使用常量定义所有翻译键
- ✅ **XAML 绑定**: 支持 XAML 标记扩展
- ✅ **ViewModel 支持**: 基类自动处理语言切换
- ✅ **持久化**: 用户语言偏好自动保存
- ✅ **可扩展**: 轻松添加新语言

---


## 🧩 核心组件

### 1. Language 枚举

定义支持的语言类型。

```csharp
// Models/Localization/Language.cs
namespace YourApp.Models.Localization;

public enum Language
{
    ChineseSimplified,
    English,
    Thai,
    Malay
}
```

### 2. LanguageInfo 类

语言显示信息。

```csharp
// Models/Localization/LanguageInfo.cs
namespace YourApp.Models.Localization;

public class LanguageInfo
{
    public Language Language { get; set; }
    public string DisplayName { get; set; } = string.Empty;
    public string NativeName { get; set; } = string.Empty;
    public string CultureCode { get; set; } = string.Empty;
}
```

### 3. TranslationKeys 类

**⚠️ 重要**: 所有翻译键的类型安全定义。

```csharp
// Models/Localization/TranslationKeys.cs
namespace YourApp.Models.Localization;

public static class TranslationKeys
{
    public static class Common
    {
        public const string Save = "Common.Save";
        public const string Cancel = "Common.Cancel";
        public const string Confirm = "Common.Confirm";
        // ... 更多通用键
    }

    public static class Navigation
    {
        public const string Title = "Navigation.Title";
        public const string MainPage = "Navigation.MainPage";
        // ... 更多导航键
    }
    
    // 为每个功能模块创建独立的静态类
}
```

**最佳实践**:
- 使用分层结构组织键（如 `Common.Save`, `Navigation.Title`）
- 每个功能模块使用独立的静态类
- 键名使用 PascalCase
- 键值使用点分隔的路径格式


### 4. LocalizationService 核心服务

**完整实现要点**:

```csharp
// Services/Localization/LocalizationService.cs
public class LocalizationService : INotifyPropertyChanged
{
    private static LocalizationService? _instance;
    private Language _currentLanguage;
    private bool _isInitialized = false;
    private readonly Dictionary<Language, Dictionary<string, string>> _resourceCache = new();

    // 单例实例
    public static LocalizationService Instance { get; internal set; }

    // 当前语言属性
    public Language CurrentLanguage
    {
        get => _currentLanguage;
        private set
        {
            if (_currentLanguage != value)
            {
                _currentLanguage = value;
                OnPropertyChanged(nameof(CurrentLanguage));
                
                // ⚠️ 关键: 通知所有绑定更新
                OnPropertyChanged("Item[]");
                OnPropertyChanged("Item");
                OnPropertyChanged(string.Empty);
            }
        }
    }

    // 索引器 - 用于 XAML 绑定
    public string this[string key] => GetString(key);

    // 语言切换事件
    public event EventHandler<LanguageChangedEventArgs>? LanguageChanged;
    public event PropertyChangedEventHandler? PropertyChanged;

    // 切换语言
    public async Task SwitchLanguageAsync(Language language)
    {
        if (CurrentLanguage == language) return;

        var oldLanguage = CurrentLanguage;
        LoadResourceFile(language);
        CurrentLanguage = language;

        // ⚠️ 关键: 在 UI 线程上通知属性变更
        if (_isInitialized)
        {
            await Avalonia.Threading.Dispatcher.UIThread.InvokeAsync(() =>
            {
                OnPropertyChanged(nameof(CurrentLanguage));
                OnPropertyChanged("Item[]");
                OnPropertyChanged("Item");
                OnPropertyChanged(string.Empty);
            });
        }

        LanguageChanged?.Invoke(this, new LanguageChangedEventArgs(oldLanguage, language));
    }

    // 获取翻译文本
    public string GetString(string key, params object[] args)
    {
        var resourceDictionary = _resourceCache.TryGetValue(CurrentLanguage, out var dict)
            ? dict
            : LoadResourceFile(CurrentLanguage);

        if (!resourceDictionary.TryGetValue(key, out var translatedText))
        {
            return key; // 找不到时返回键名
        }

        return args.Length == 0 ? translatedText : string.Format(translatedText, args);
    }

    // 标记为已初始化（UI 线程可用）
    public void MarkAsInitialized()
    {
        _isInitialized = true;
    }

    // 清除缓存
    public void ClearCache()
    {
        _resourceCache.Clear();
    }
}
```

**关键点**:
1. ✅ 使用单例模式
2. ✅ 实现 `INotifyPropertyChanged`
3. ✅ 提供索引器用于 XAML 绑定
4. ✅ 在 UI 线程上更新属性
5. ✅ 支持缓存清除


### 5. LocalizeExtension XAML 标记扩展

```csharp
// Extensions/LocalizeExtension.cs
using Avalonia.Data;
using Avalonia.Markup.Xaml;

namespace YourApp.Extensions;

public class LocalizeExtension : MarkupExtension
{
    public string Key { get; set; } = string.Empty;

    public override object ProvideValue(IServiceProvider serviceProvider)
    {
        if (string.IsNullOrEmpty(Key))
            return new Binding();

        return new Binding
        {
            Source = LocalizationService.Instance,
            Path = $"[{Key}]",
            Mode = BindingMode.OneWay
        };
    }
}
```

**使用方式**:
```xml
<TextBlock Text="{loc:Localize Key='Common.Save'}" />
```

### 6. LocalizableViewModel 基类

```csharp
// ViewModels/Base/LocalizableViewModel.cs
namespace YourApp.ViewModels.Base;

public abstract class LocalizableViewModel : ViewModelBase, IDisposable
{
    protected readonly LocalizationService _localization;
    private bool _disposed = false;

    protected LocalizableViewModel(LocalizationService localization)
    {
        _localization = localization ?? throw new ArgumentNullException(nameof(localization));
        _localization.LanguageChanged += OnLanguageChanged;
    }

    // 获取翻译文本
    protected string GetString(string key, params object[] args)
    {
        return _localization.GetString(key, args);
    }

    // 语言切换时调用 - 子类可重写
    protected virtual void OnLanguageChanged(object? sender, LanguageChangedEventArgs e)
    {
        // 子类在这里更新需要多语言的属性
    }

    public void Dispose()
    {
        if (!_disposed)
        {
            _localization.LanguageChanged -= OnLanguageChanged;
            _disposed = true;
        }
        GC.SuppressFinalize(this);
    }
}
```

**使用示例**:
```csharp
public partial class MyViewModel : LocalizableViewModel
{
    [ObservableProperty]
    private string _statusText = string.Empty;

    public MyViewModel(LocalizationService localization) : base(localization)
    {
        UpdateStatusText();
    }

    protected override void OnLanguageChanged(object? sender, LanguageChangedEventArgs e)
    {
        base.OnLanguageChanged(sender, e);
        UpdateStatusText();
    }

    private void UpdateStatusText()
    {
        StatusText = GetString(TranslationKeys.Status.Connected);
    }
}
```


---

## 📝 实现步骤

### 步骤 1: 创建目录结构

```
YourApp/
├── Models/
│   └── Localization/
│       ├── Language.cs
│       ├── LanguageInfo.cs
│       ├── TranslationKeys.cs
│       └── LanguageChangedEventArgs.cs
├── Services/
│   └── Localization/
│       └── LocalizationService.cs
├── Extensions/
│   └── LocalizeExtension.cs
├── ViewModels/
│   └── Base/
│       └── LocalizableViewModel.cs
└── Assets/
    └── Localization/
        ├── zh-CN.json
        ├── en-US.json
        ├── th-TH.json
        └── ms-MY.json
```

### 步骤 2: 创建资源文件

**zh-CN.json 示例**:
```json
{
  "Common": {
    "Save": "保存",
    "Cancel": "取消",
    "Confirm": "确认",
    "Delete": "删除"
  },
  "Navigation": {
    "Title": "应用标题",
    "MainPage": "主页",
    "Settings": "设置"
  },
  "Status": {
    "Connected": "已连接",
    "Disconnected": "未连接"
  }
}
```

**⚠️ 重要**: 
- 使用 UTF-8 编码保存
- 确保 JSON 格式正确
- 所有语言文件结构必须一致

### 步骤 3: 配置项目文件

在 `.csproj` 中添加资源文件复制配置:

```xml
<ItemGroup>
  <None Update="Assets\Localization\*.json">
    <CopyToOutputDirectory>PreserveNewest</CopyToOutputDirectory>
  </None>
</ItemGroup>
```

### 步骤 4: 注册服务

在 `AppCore.cs` 或启动类中:

```csharp
public class AppCore
{
    public async Task OnInitializeAsync()
    {
        // 注册 LocalizationService
        var localizationService = new LocalizationService();
        Container.RegisterSingleton<LocalizationService>(localizationService);

        // 初始化多语言服务
        await InitializeLocalizationServiceAsync(localizationService);
    }

    private async Task InitializeLocalizationServiceAsync(LocalizationService service)
    {
        // ⚠️ 关键: 清除缓存，确保加载最新资源
        service.ClearCache();

        // 从配置加载用户偏好语言
        var preferredLanguage = LoadUserPreferredLanguage();
        await service.SwitchLanguageAsync(preferredLanguage);
    }
}
```

### 步骤 5: 在 App.axaml.cs 中标记初始化完成

```csharp
public class App : Application
{
    public override void OnFrameworkInitializationCompleted()
    {
        // ⚠️ 关键: 标记 UI 线程已就绪
        var localization = AppCore.Container.Resolve<LocalizationService>();
        localization.MarkAsInitialized();

        base.OnFrameworkInitializationCompleted();
    }
}
```


---

## 🎨 XAML 绑定

### 基本用法

#### 1. 添加命名空间

在 XAML 文件顶部添加:

```xml
<UserControl xmlns:loc="clr-namespace:YourApp.Extensions"
             ...>
```

#### 2. 绑定文本

```xml
<!-- TextBlock -->
<TextBlock Text="{loc:Localize Key='Common.Save'}" />

<!-- Button -->
<Button Content="{loc:Localize Key='Common.Confirm'}" />

<!-- DataGrid Header -->
<DataGridTextColumn Header="{loc:Localize Key='Table.Name'}" />

<!-- TabItem Header -->
<TabItem Header="{loc:Localize Key='Navigation.Settings'}">
    ...
</TabItem>
```

### ⚠️ 常见错误

#### 错误 1: 键名不加引号

```xml
<!-- ❌ 错误 -->
<TextBlock Text="{loc:Localize Key=Common.Save}" />

<!-- ✅ 正确 -->
<TextBlock Text="{loc:Localize Key='Common.Save'}" />
```

#### 错误 2: 使用常量名而非键值

```csharp
// TranslationKeys.cs
public static class Navigation
{
    public const string NavigationLabel = "Navigation.Navigation";
}
```

```xml
<!-- ❌ 错误: 使用常量名 -->
<TextBlock Text="{loc:Localize Key='Navigation.NavigationLabel'}" />

<!-- ✅ 正确: 使用键值 -->
<TextBlock Text="{loc:Localize Key='Navigation.Navigation'}" />
```

#### 错误 3: 键名拼写错误

```xml
<!-- ❌ 错误: 拼写错误 -->
<TextBlock Text="{loc:Localize Key='Common.Savee'}" />

<!-- ✅ 正确 -->
<TextBlock Text="{loc:Localize Key='Common.Save'}" />
```

**提示**: 使用 `TranslationKeys` 常量可以避免拼写错误:
```csharp
// 在 C# 代码中
var text = GetString(TranslationKeys.Common.Save);
```

### 复杂场景

#### 带参数的翻译

JSON:
```json
{
  "Messages": {
    "Welcome": "欢迎, {0}!"
  }
}
```

C# 代码:
```csharp
var message = GetString(TranslationKeys.Messages.Welcome, userName);
```

#### 动态内容

对于需要动态更新的内容，在 ViewModel 中使用属性:

```csharp
[ObservableProperty]
private string _statusText;

private void UpdateStatus()
{
    StatusText = _isConnected 
        ? GetString(TranslationKeys.Status.Connected)
        : GetString(TranslationKeys.Status.Disconnected);
}

protected override void OnLanguageChanged(object? sender, LanguageChangedEventArgs e)
{
    base.OnLanguageChanged(sender, e);
    UpdateStatus(); // 语言切换时更新
}
```

XAML:
```xml
<TextBlock Text="{Binding StatusText}" />
```


---

## 🔧 ViewModel 集成

### 标准 ViewModel

```csharp
public partial class MyViewModel : LocalizableViewModel
{
    private readonly MyService _service;

    // ⚠️ 关键: 注入 LocalizationService 并传递给基类
    public MyViewModel(
        MyService service,
        LocalizationService localization) : base(localization)
    {
        _service = service;
        Initialize();
    }

    // 设计时构造函数
    public MyViewModel() : base(null!)
    {
        // 仅用于 XAML 设计器
    }

    private void Initialize()
    {
        UpdateTexts();
    }

    // 更新所有需要多语言的文本
    private void UpdateTexts()
    {
        Title = GetString(TranslationKeys.MyModule.Title);
        Description = GetString(TranslationKeys.MyModule.Description);
    }

    // 语言切换时自动调用
    protected override void OnLanguageChanged(object? sender, LanguageChangedEventArgs e)
    {
        base.OnLanguageChanged(sender, e);
        UpdateTexts();
    }
}
```

### ⚠️ 设计时构造函数问题

**问题**: 继承 `LocalizableViewModel` 后，无参构造函数会报错。

**解决方案**: 传递 `null!` 给基类

```csharp
// ✅ 正确
public MyViewModel() : base(null!)
{
    // 设计时构造函数
}

// ❌ 错误
public MyViewModel()
{
    // 编译错误: 没有调用基类构造函数
}
```

### 状态文本更新模式

```csharp
public partial class DeviceViewModel : LocalizableViewModel
{
    [ObservableProperty]
    private string _connectionStatus = string.Empty;

    private bool _isConnected;

    public DeviceViewModel(LocalizationService localization) : base(localization)
    {
        UpdateConnectionStatus();
    }

    // 连接状态改变时
    private void OnConnectionChanged(bool isConnected)
    {
        _isConnected = isConnected;
        UpdateConnectionStatus();
    }

    // 更新连接状态文本
    private void UpdateConnectionStatus()
    {
        ConnectionStatus = _isConnected
            ? GetString(TranslationKeys.Status.Connected)
            : GetString(TranslationKeys.Status.Disconnected);
    }

    // 语言切换时更新
    protected override void OnLanguageChanged(object? sender, LanguageChangedEventArgs e)
    {
        base.OnLanguageChanged(sender, e);
        UpdateConnectionStatus();
    }
}
```


---

## ⚠️ 常见问题与解决方案

### 问题 1: 语言切换后 XAML 绑定不更新

**症状**: 切换语言后，使用 `{loc:Localize}` 的文本没有更新。

**原因**: `PropertyChanged` 事件没有正确触发。

**解决方案**:

```csharp
public Language CurrentLanguage
{
    get => _currentLanguage;
    private set
    {
        if (_currentLanguage != value)
        {
            _currentLanguage = value;
            
            // ✅ 必须通知这些属性
            OnPropertyChanged(nameof(CurrentLanguage));
            OnPropertyChanged("Item[]");      // 索引器
            OnPropertyChanged("Item");        // 索引器
            OnPropertyChanged(string.Empty);  // 所有属性
        }
    }
}
```

### 问题 2: 应用启动时卡死

**症状**: 应用在启动时卡住不动。

**原因**: 在 UI 线程未就绪时使用 `Dispatcher.UIThread`。

**解决方案**:

```csharp
// LocalizationService.cs
private bool _isInitialized = false;

public void MarkAsInitialized()
{
    _isInitialized = true;
}

public async Task SwitchLanguageAsync(Language language)
{
    // ...
    
    // ✅ 只在 UI 线程就绪后使用 Dispatcher
    if (_isInitialized)
    {
        await Dispatcher.UIThread.InvokeAsync(() =>
        {
            OnPropertyChanged(nameof(CurrentLanguage));
            // ...
        });
    }
    else
    {
        // 启动时直接更新
        OnPropertyChanged(nameof(CurrentLanguage));
    }
}
```

```csharp
// App.axaml.cs
public override void OnFrameworkInitializationCompleted()
{
    var localization = Container.Resolve<LocalizationService>();
    localization.MarkAsInitialized(); // ✅ 标记 UI 线程已就绪
    
    base.OnFrameworkInitializationCompleted();
}
```

### 问题 3: 资源文件更新后不生效

**症状**: 修改了 JSON 文件，但应用中显示的还是旧内容。

**原因**: 
1. 资源文件没有复制到输出目录
2. 缓存没有清除

**解决方案**:

1. **确保文件复制配置**:
```xml
<ItemGroup>
  <None Update="Assets\Localization\*.json">
    <CopyToOutputDirectory>PreserveNewest</CopyToOutputDirectory>
  </None>
</ItemGroup>
```

2. **手动复制文件** (开发时):
```powershell
Copy-Item "YourApp\Assets\Localization\*.json" "YourApp\bin\Debug\net8.0\Assets\Localization\" -Force
```

3. **启动时清除缓存**:
```csharp
private async Task InitializeLocalizationServiceAsync(LocalizationService service)
{
    service.ClearCache(); // ✅ 清除缓存
    await service.SwitchLanguageAsync(preferredLanguage);
}
```


### 问题 4: Tab 标题显示键名而非翻译文本

**症状**: Tab 标题显示 `"UnifiedMode.FlowLineData"` 而不是 `"分流线数据"`。

**原因**: 输出目录中的资源文件是旧版本。

**解决方案**:

1. 检查输出目录文件:
```powershell
Get-Content "bin\Debug\net8.0\Assets\Localization\zh-CN.json" -Encoding UTF8
```

2. 强制复制最新文件:
```powershell
Copy-Item "Assets\Localization\*.json" "bin\Debug\net8.0\Assets\Localization\" -Force
```

3. 清理并重新生成项目:
```powershell
dotnet clean
dotnet build
```

### 问题 5: 中文显示为乱码

**症状**: JSON 文件中的中文显示为乱码字符。

**原因**: 文件编码不是 UTF-8。

**解决方案**:

1. 使用 UTF-8 编码保存所有 JSON 文件
2. 读取时指定编码:
```csharp
var jsonContent = await File.ReadAllTextAsync(filePath, Encoding.UTF8);
```

3. PowerShell 读取时指定编码:
```powershell
Get-Content "file.json" -Encoding UTF8
```

### 问题 6: ViewModel 中的文本不更新

**症状**: XAML 绑定的文本更新了，但 ViewModel 属性中的文本没有更新。

**原因**: 没有重写 `OnLanguageChanged` 方法。

**解决方案**:

```csharp
public partial class MyViewModel : LocalizableViewModel
{
    [ObservableProperty]
    private string _statusText;

    // ✅ 必须重写此方法
    protected override void OnLanguageChanged(object? sender, LanguageChangedEventArgs e)
    {
        base.OnLanguageChanged(sender, e);
        
        // 更新所有需要多语言的属性
        UpdateStatusText();
    }

    private void UpdateStatusText()
    {
        StatusText = GetString(TranslationKeys.Status.Connected);
    }
}
```

### 问题 7: 左侧菜单文本不更新

**症状**: 切换语言后，右下角状态更新了，但左侧菜单没有更新。

**原因**: `OnPropertyChanged` 使用了异步 `Post` 导致通知丢失。

**解决方案**:

```csharp
// ❌ 错误: 使用 Post 可能丢失通知
Dispatcher.UIThread.Post(() => OnPropertyChanged(...));

// ✅ 正确: 使用 InvokeAsync 确保同步执行
await Dispatcher.UIThread.InvokeAsync(() => 
{
    OnPropertyChanged(nameof(CurrentLanguage));
    OnPropertyChanged("Item[]");
    OnPropertyChanged("Item");
    OnPropertyChanged(string.Empty);
});
```


---

## ✅ 最佳实践

### 1. 翻译键命名规范

```csharp
// ✅ 好的命名
public static class TranslationKeys
{
    public static class Common
    {
        public const string Save = "Common.Save";
        public const string Cancel = "Common.Cancel";
    }
    
    public static class UserManagement
    {
        public const string Title = "UserManagement.Title";
        public const string AddUser = "UserManagement.AddUser";
    }
}
```

**规则**:
- 使用分层结构（模块.功能）
- 键名使用 PascalCase
- 键值使用点分隔路径
- 按功能模块分组

### 2. JSON 文件组织

```json
{
  "Common": {
    "Save": "保存",
    "Cancel": "取消"
  },
  "Navigation": {
    "Title": "导航",
    "MainPage": "主页"
  },
  "UserManagement": {
    "Title": "用户管理",
    "AddUser": "添加用户"
  }
}
```

**规则**:
- 保持所有语言文件结构一致
- 使用缩进格式化（2或4空格）
- 按字母顺序排序（可选）
- 添加注释说明（如果工具支持）

### 3. ViewModel 模式

```csharp
public partial class MyViewModel : LocalizableViewModel
{
    // 1. 依赖注入
    public MyViewModel(
        MyService service,
        LocalizationService localization) : base(localization)
    {
        _service = service;
        Initialize();
    }

    // 2. 设计时构造函数
    public MyViewModel() : base(null!) { }

    // 3. 初始化方法
    private void Initialize()
    {
        UpdateAllTexts();
    }

    // 4. 统一的文本更新方法
    private void UpdateAllTexts()
    {
        Title = GetString(TranslationKeys.MyModule.Title);
        Description = GetString(TranslationKeys.MyModule.Description);
        // ... 更新所有文本
    }

    // 5. 重写语言切换处理
    protected override void OnLanguageChanged(object? sender, LanguageChangedEventArgs e)
    {
        base.OnLanguageChanged(sender, e);
        UpdateAllTexts();
    }
}
```

### 4. XAML 绑定模式

```xml
<!-- 1. 静态文本 - 使用 loc:Localize -->
<TextBlock Text="{loc:Localize Key='Common.Save'}" />

<!-- 2. 动态文本 - 绑定到 ViewModel 属性 -->
<TextBlock Text="{Binding StatusText}" />

<!-- 3. 复杂场景 - 在 ViewModel 中组合 -->
<TextBlock Text="{Binding FormattedMessage}" />
```

### 5. 资源文件管理

**开发流程**:

1. **添加新键**:
   - 在 `TranslationKeys.cs` 中定义常量
   - 在所有语言的 JSON 文件中添加翻译
   - 验证所有文件结构一致

2. **修改翻译**:
   - 直接修改 JSON 文件
   - 复制到输出目录
   - 清除缓存并重启应用

3. **添加新语言**:
   - 在 `Language` 枚举中添加新语言
   - 创建新的 JSON 文件
   - 在 `LocalizationService` 中添加映射
   - 更新语言选择对话框

### 6. 测试策略

```csharp
// 单元测试示例
[Fact]
public void GetString_WithValidKey_ReturnsTranslation()
{
    var service = new LocalizationService();
    service.SwitchLanguageAsync(Language.ChineseSimplified).Wait();
    
    var result = service.GetString("Common.Save");
    
    Assert.Equal("保存", result);
}

[Fact]
public void GetString_WithInvalidKey_ReturnsKey()
{
    var service = new LocalizationService();
    
    var result = service.GetString("Invalid.Key");
    
    Assert.Equal("Invalid.Key", result);
}
```


---

## 📚 完整示例

### 示例 1: 简单的设置页面

**TranslationKeys.cs**:
```csharp
public static class Settings
{
    public const string Title = "Settings.Title";
    public const string Language = "Settings.Language";
    public const string Theme = "Settings.Theme";
    public const string SaveSuccess = "Settings.SaveSuccess";
}
```

**zh-CN.json**:
```json
{
  "Settings": {
    "Title": "设置",
    "Language": "语言",
    "Theme": "主题",
    "SaveSuccess": "设置已保存"
  }
}
```

**SettingsViewModel.cs**:
```csharp
public partial class SettingsViewModel : LocalizableViewModel
{
    [ObservableProperty]
    private string _title = string.Empty;

    [ObservableProperty]
    private string _languageLabel = string.Empty;

    [ObservableProperty]
    private string _themeLabel = string.Empty;

    public SettingsViewModel(LocalizationService localization) : base(localization)
    {
        UpdateTexts();
    }

    public SettingsViewModel() : base(null!) { }

    private void UpdateTexts()
    {
        Title = GetString(TranslationKeys.Settings.Title);
        LanguageLabel = GetString(TranslationKeys.Settings.Language);
        ThemeLabel = GetString(TranslationKeys.Settings.Theme);
    }

    protected override void OnLanguageChanged(object? sender, LanguageChangedEventArgs e)
    {
        base.OnLanguageChanged(sender, e);
        UpdateTexts();
    }

    [RelayCommand]
    private async Task SaveSettings()
    {
        // 保存逻辑...
        
        var message = GetString(TranslationKeys.Settings.SaveSuccess);
        await ShowMessageAsync(message);
    }
}
```

**SettingsView.axaml**:
```xml
<UserControl xmlns="https://github.com/avaloniaui"
             xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
             xmlns:loc="clr-namespace:YourApp.Extensions"
             x:Class="YourApp.Views.SettingsView">
    
    <StackPanel Spacing="16" Margin="20">
        <!-- 标题 -->
        <TextBlock Text="{Binding Title}" 
                   FontSize="24" 
                   FontWeight="Bold" />
        
        <!-- 语言设置 -->
        <StackPanel Spacing="8">
            <TextBlock Text="{Binding LanguageLabel}" 
                       FontWeight="SemiBold" />
            <ComboBox ItemsSource="{Binding Languages}"
                      SelectedItem="{Binding SelectedLanguage}" />
        </StackPanel>
        
        <!-- 主题设置 -->
        <StackPanel Spacing="8">
            <TextBlock Text="{Binding ThemeLabel}" 
                       FontWeight="SemiBold" />
            <ComboBox ItemsSource="{Binding Themes}"
                      SelectedItem="{Binding SelectedTheme}" />
        </StackPanel>
        
        <!-- 保存按钮 -->
        <Button Content="{loc:Localize Key='Common.Save'}"
                Command="{Binding SaveSettingsCommand}"
                HorizontalAlignment="Right" />
    </StackPanel>
</UserControl>
```


### 示例 2: 带状态的设备监控页面

**TranslationKeys.cs**:
```csharp
public static class DeviceMonitor
{
    public const string Title = "DeviceMonitor.Title";
    public const string DeviceStatus = "DeviceMonitor.DeviceStatus";
    public const string LastUpdate = "DeviceMonitor.LastUpdate";
    public const string Refresh = "DeviceMonitor.Refresh";
}

public static class Status
{
    public const string Connected = "Status.Connected";
    public const string Disconnected = "Status.Disconnected";
    public const string Connecting = "Status.Connecting";
}
```

**DeviceMonitorViewModel.cs**:
```csharp
public partial class DeviceMonitorViewModel : LocalizableViewModel
{
    private readonly IDeviceService _deviceService;

    [ObservableProperty]
    private string _title = string.Empty;

    [ObservableProperty]
    private string _deviceStatusLabel = string.Empty;

    [ObservableProperty]
    private string _deviceStatusText = string.Empty;

    [ObservableProperty]
    private string _lastUpdateLabel = string.Empty;

    private DeviceConnectionState _connectionState;

    public DeviceMonitorViewModel(
        IDeviceService deviceService,
        LocalizationService localization) : base(localization)
    {
        _deviceService = deviceService;
        _deviceService.ConnectionStateChanged += OnConnectionStateChanged;
        
        UpdateTexts();
        UpdateDeviceStatus();
    }

    public DeviceMonitorViewModel() : base(null!) { }

    private void UpdateTexts()
    {
        Title = GetString(TranslationKeys.DeviceMonitor.Title);
        DeviceStatusLabel = GetString(TranslationKeys.DeviceMonitor.DeviceStatus);
        LastUpdateLabel = GetString(TranslationKeys.DeviceMonitor.LastUpdate);
    }

    private void UpdateDeviceStatus()
    {
        DeviceStatusText = _connectionState switch
        {
            DeviceConnectionState.Connected => GetString(TranslationKeys.Status.Connected),
            DeviceConnectionState.Disconnected => GetString(TranslationKeys.Status.Disconnected),
            DeviceConnectionState.Connecting => GetString(TranslationKeys.Status.Connecting),
            _ => string.Empty
        };
    }

    protected override void OnLanguageChanged(object? sender, LanguageChangedEventArgs e)
    {
        base.OnLanguageChanged(sender, e);
        UpdateTexts();
        UpdateDeviceStatus(); // ⚠️ 重要: 更新状态文本
    }

    private void OnConnectionStateChanged(DeviceConnectionState state)
    {
        _connectionState = state;
        UpdateDeviceStatus();
    }

    [RelayCommand]
    private async Task Refresh()
    {
        await _deviceService.RefreshAsync();
    }
}
```

**DeviceMonitorView.axaml**:
```xml
<UserControl xmlns="https://github.com/avaloniaui"
             xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
             xmlns:loc="clr-namespace:YourApp.Extensions"
             x:Class="YourApp.Views.DeviceMonitorView">
    
    <Grid RowDefinitions="Auto,*" Margin="20">
        <!-- 标题栏 -->
        <StackPanel Grid.Row="0" Spacing="16" Margin="0,0,0,20">
            <TextBlock Text="{Binding Title}" 
                       FontSize="24" 
                       FontWeight="Bold" />
            
            <!-- 设备状态 -->
            <StackPanel Orientation="Horizontal" Spacing="8">
                <TextBlock Text="{Binding DeviceStatusLabel}" 
                           FontWeight="SemiBold" />
                <TextBlock Text="{Binding DeviceStatusText}" 
                           Foreground="Green" />
            </StackPanel>
            
            <!-- 刷新按钮 -->
            <Button Content="{loc:Localize Key='DeviceMonitor.Refresh'}"
                    Command="{Binding RefreshCommand}" />
        </StackPanel>
        
        <!-- 设备列表 -->
        <DataGrid Grid.Row="1" 
                  ItemsSource="{Binding Devices}"
                  AutoGenerateColumns="False">
            <DataGrid.Columns>
                <DataGridTextColumn Header="{loc:Localize Key='Table.Name'}" 
                                    Binding="{Binding Name}" />
                <DataGridTextColumn Header="{loc:Localize Key='Table.Status'}" 
                                    Binding="{Binding Status}" />
                <DataGridTextColumn Header="{loc:Localize Key='DeviceMonitor.LastUpdate'}" 
                                    Binding="{Binding LastUpdate}" />
            </DataGrid.Columns>
        </DataGrid>
    </Grid>
</UserControl>
```


---

## 🚀 快速开始检查清单

使用此清单确保多语言功能正确实现：

### 基础设置
- [ ] 创建 `Language` 枚举
- [ ] 创建 `LanguageInfo` 类
- [ ] 创建 `TranslationKeys` 类
- [ ] 创建 `LocalizationService` 类
- [ ] 创建 `LocalizeExtension` 类
- [ ] 创建 `LocalizableViewModel` 基类
- [ ] 创建所有语言的 JSON 资源文件

### 项目配置
- [ ] 在 `.csproj` 中配置资源文件复制
- [ ] 在 IOC 容器中注册 `LocalizationService`
- [ ] 在 `AppCore` 中初始化多语言服务
- [ ] 在 `App.axaml.cs` 中调用 `MarkAsInitialized()`

### XAML 集成
- [ ] 在 XAML 中添加 `xmlns:loc` 命名空间
- [ ] 使用 `{loc:Localize Key='...'}` 绑定所有静态文本
- [ ] 确保所有键名使用单引号
- [ ] 验证键名与 JSON 文件中的键匹配

### ViewModel 集成
- [ ] ViewModel 继承 `LocalizableViewModel`
- [ ] 构造函数注入 `LocalizationService`
- [ ] 添加设计时构造函数（传递 `null!`）
- [ ] 重写 `OnLanguageChanged` 方法
- [ ] 在 `OnLanguageChanged` 中更新所有文本属性

### 测试验证
- [ ] 启动应用，检查默认语言显示正确
- [ ] 切换语言，验证所有文本立即更新
- [ ] 检查 XAML 绑定的文本是否更新
- [ ] 检查 ViewModel 属性的文本是否更新
- [ ] 验证 DataGrid 表头是否更新
- [ ] 验证 Tab 标题是否更新
- [ ] 重启应用，验证语言偏好被保存

### 常见问题检查
- [ ] 资源文件是否使用 UTF-8 编码
- [ ] 资源文件是否复制到输出目录
- [ ] 所有语言文件结构是否一致
- [ ] `PropertyChanged` 事件是否正确触发
- [ ] UI 线程是否正确处理
- [ ] 缓存是否在启动时清除

---

## 📖 参考资源

### 相关文件清单

```
核心文件:
├── Models/Localization/
│   ├── Language.cs                    # 语言枚举
│   ├── LanguageInfo.cs                # 语言信息
│   ├── TranslationKeys.cs             # 翻译键常量
│   └── LanguageChangedEventArgs.cs    # 事件参数
├── Services/Localization/
│   └── LocalizationService.cs         # 核心服务
├── Extensions/
│   └── LocalizeExtension.cs           # XAML 扩展
├── ViewModels/Base/
│   └── LocalizableViewModel.cs        # ViewModel 基类
└── Assets/Localization/
    ├── zh-CN.json                     # 中文资源
    ├── en-US.json                     # 英文资源
    ├── th-TH.json                     # 泰语资源
    └── ms-MY.json                     # 马来语资源
```

### 关键概念

1. **单例模式**: `LocalizationService` 使用单例确保全局唯一
2. **观察者模式**: 通过 `INotifyPropertyChanged` 实现自动更新
3. **依赖注入**: ViewModel 通过构造函数注入服务
4. **标记扩展**: XAML 使用自定义标记扩展绑定翻译
5. **事件驱动**: 语言切换通过事件通知所有订阅者

### 性能优化

1. **资源缓存**: 已加载的资源文件缓存在内存中
2. **延迟加载**: 只在需要时加载特定语言的资源
3. **批量更新**: 使用 `string.Empty` 通知所有属性一次性更新

---

## 🎯 总结

本指南提供了一套完整的 Avalonia 多语言实现方案，包括：

✅ **完整的架构设计** - 清晰的组件职责划分  
✅ **详细的实现步骤** - 从零开始的完整流程  
✅ **实用的代码示例** - 可直接使用的代码模板  
✅ **常见问题解决** - 避免踩坑的经验总结  
✅ **最佳实践指南** - 提高代码质量的建议  

遵循本指南，你可以在任何 Avalonia 项目中快速实现专业的多语言支持！

---

**文档版本**: 1.0  
**最后更新**: 2026-02-06  
**适用框架**: Avalonia 11.x, .NET 8.0+

