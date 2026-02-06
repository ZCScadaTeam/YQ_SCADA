using System.Reflection;
using DiskSortMachine.APP.Models.Localization;
using DiskSortMachine.APP.Services.Localization;
using DiskSortMachine.APP.Views;
using DiskSortMachine.APP.Attribute;

namespace DiskSortMachine.APP.ViewModels.Base;

/// <summary>
/// 支持多语言的ViewModel基类
/// 提供自动订阅语言切换事件和翻译文本获取功能
/// </summary>
public abstract class LocalizableViewModel : ViewModelBase, IDisposable
{
    protected readonly LocalizationService _localization;
    private bool _disposed = false;

    /// <summary>
    /// 构造函数
    /// </summary>
    /// <param name="localization">多语言服务</param>
    protected LocalizableViewModel(LocalizationService localization)
    {
        _localization = localization ?? throw new ArgumentNullException(nameof(localization));
        _localization.LanguageChanged += OnLanguageChanged;
    }

    /// <summary>
    /// 获取翻译文本
    /// </summary>
    /// <param name="key">翻译键</param>
    /// <param name="args">格式化参数</param>
    /// <returns>翻译文本</returns>
    protected string GetString(string key, params object[] args)
    {
        return _localization.GetString(key, args);
    }

    /// <summary>
    /// 语言切换事件处理
    /// 子类可以重写此方法以更新需要多语言的属性
    /// </summary>
    /// <param name="sender">事件发送者</param>
    /// <param name="e">事件参数</param>
    protected virtual void OnLanguageChanged(object? sender, LanguageChangedEventArgs e)
    {
        // 自动更新标记了LocalizedProperty特性的属性
        UpdateLocalizedProperties();
    }

    /// <summary>
    /// 自动更新所有标记了LocalizedProperty特性的属性
    /// </summary>
    private void UpdateLocalizedProperties()
    {
        var type = GetType();
        var properties = type.GetProperties(BindingFlags.Public | BindingFlags.Instance);

        foreach (var property in properties)
        {
            var attribute = property.GetCustomAttribute<LocalizedPropertyAttribute>();
            if (attribute != null)
            {
                // 触发属性变更通知
                OnPropertyChanged(property.Name);
            }
        }
    }

    /// <summary>
    /// 释放资源
    /// </summary>
    public void Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
    }

    /// <summary>
    /// 释放资源的实际实现
    /// </summary>
    /// <param name="disposing">是否正在释放托管资源</param>
    protected virtual void Dispose(bool disposing)
    {
        if (!_disposed)
        {
            if (disposing)
            {
                // 取消订阅语言切换事件
                _localization.LanguageChanged -= OnLanguageChanged;
            }

            _disposed = true;
        }
    }

    /// <summary>
    /// 析构函数
    /// </summary>
    ~LocalizableViewModel()
    {
        Dispose(false);
    }
}
