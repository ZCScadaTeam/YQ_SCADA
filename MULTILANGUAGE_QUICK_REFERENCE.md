# 多语言实现快速参考卡

## 🚀 5分钟快速开始

### 1. 创建核心文件

```bash
# 目录结构
Models/Localization/
  - Language.cs
  - TranslationKeys.cs
Services/Localization/
  - LocalizationService.cs
Extensions/
  - LocalizeExtension.cs
ViewModels/Base/
  - LocalizableViewModel.cs
Assets/Localization/
  - zh-CN.json
  - en-US.json
```

### 2. XAML 绑定语法

```xml
<!-- 添加命名空间 -->
<UserControl xmlns:loc="clr-namespace:YourApp.Extensions">

<!-- 绑定文本 -->
<TextBlock Text="{loc:Localize Key='Common.Save'}" />
<Button Content="{loc:Localize Key='Common.Confirm'}" />
<DataGridTextColumn Header="{loc:Localize Key='Table.Name'}" />
```

### 3. ViewModel 模板

```csharp
public partial class MyViewModel : LocalizableViewModel
{
    public MyViewModel(LocalizationService localization) : base(localization)
    {
        UpdateTexts();
    }

    public MyViewModel() : base(null!) { } // 设计时

    private void UpdateTexts()
    {
        Title = GetString(TranslationKeys.MyModule.Title);
    }

    protected override void OnLanguageChanged(object? sender, LanguageChangedEventArgs e)
    {
        base.OnLanguageChanged(sender, e);
        UpdateTexts();
    }
}
```

---

## ⚠️ 常见错误速查

| 错误 | 原因 | 解决方案 |
|------|------|----------|
| 键名显示而非翻译 | 资源文件未复制 | `Copy-Item Assets\Localization\*.json bin\...` |
| 语言切换不生效 | 未通知属性变更 | 确保调用 `OnPropertyChanged("Item[]")` |
| 应用启动卡死 | UI线程未就绪 | 调用 `MarkAsInitialized()` |
| 中文显示乱码 | 编码问题 | 使用 UTF-8 编码保存 |
| ViewModel文本不更新 | 未重写方法 | 重写 `OnLanguageChanged` |

---

## 📋 实现检查清单

```
基础设置:
☐ 创建 Language 枚举
☐ 创建 TranslationKeys 类
☐ 创建 LocalizationService
☐ 创建 LocalizeExtension
☐ 创建 LocalizableViewModel
☐ 创建 JSON 资源文件

配置:
☐ .csproj 配置文件复制
☐ 注册 IOC 服务
☐ 初始化服务
☐ 调用 MarkAsInitialized()

XAML:
☐ 添加 xmlns:loc
☐ 使用 {loc:Localize Key='...'}
☐ 键名加单引号

ViewModel:
☐ 继承 LocalizableViewModel
☐ 注入 LocalizationService
☐ 设计时构造函数
☐ 重写 OnLanguageChanged

测试:
☐ 默认语言正确
☐ 切换语言生效
☐ XAML 文本更新
☐ ViewModel 文本更新
☐ 重启保持语言
```

---

## 🔧 调试命令

```powershell
# 检查资源文件
Get-Content "bin\Debug\net8.0\Assets\Localization\zh-CN.json" -Encoding UTF8

# 复制资源文件
Copy-Item "Assets\Localization\*.json" "bin\Debug\net8.0\Assets\Localization\" -Force

# 清理重建
dotnet clean
dotnet build

# 检查文件编码
[System.IO.File]::ReadAllText("file.json") | Out-Null
```

---

## 💡 最佳实践速记

1. **键名规范**: `Module.Feature` (如 `Common.Save`)
2. **XAML绑定**: 始终使用单引号 `Key='...'`
3. **ViewModel**: 在 `OnLanguageChanged` 中更新所有文本
4. **资源文件**: 保持所有语言结构一致
5. **调试**: 启动时清除缓存 `ClearCache()`

---

## 📞 问题排查流程

```
问题: 文本不更新
  ↓
检查: 资源文件是否在输出目录?
  ↓ 否
  复制文件到输出目录
  ↓ 是
检查: PropertyChanged 是否触发?
  ↓ 否
  添加 OnPropertyChanged("Item[]")
  ↓ 是
检查: ViewModel 是否重写 OnLanguageChanged?
  ↓ 否
  重写方法并更新文本
  ↓ 是
检查: 键名是否正确?
  ↓ 否
  修正键名（使用 TranslationKeys 常量）
  ↓ 是
问题解决 ✓
```

---

**快速参考版本**: 1.0  
**完整文档**: 见 `MULTILANGUAGE_IMPLEMENTATION_GUIDE.md`

