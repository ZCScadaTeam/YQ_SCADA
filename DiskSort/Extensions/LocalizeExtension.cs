using Avalonia.Data;
using Avalonia.Markup.Xaml;
using DiskSortMachine.APP.Services.Localization;
using System;
using System.Diagnostics;

namespace DiskSortMachine.APP.Extensions;

/// <summary>
/// XAML标记扩展，用于在XAML中绑定多语言文本
/// </summary>
public class LocalizeExtension : MarkupExtension
{
    /// <summary>
    /// 翻译键
    /// </summary>
    public string Key { get; set; } = string.Empty;

    /// <summary>
    /// 提供绑定值
    /// </summary>
    /// <param name="serviceProvider">服务提供者</param>
    /// <returns>绑定对象</returns>
    public override object ProvideValue(IServiceProvider serviceProvider)
    {
        Debug.WriteLine($"[LocalizeExtension] ProvideValue called with Key: '{Key}'");
        
        if (string.IsNullOrEmpty(Key))
        {
            Debug.WriteLine($"[LocalizeExtension] Key is empty, returning empty binding");
            return new Binding();
        }

        // 创建绑定到LocalizationService的索引器
        var binding = new Binding
        {
            Source = LocalizationService.Instance,
            Path = $"[{Key}]",
            Mode = BindingMode.OneWay
        };

        Debug.WriteLine($"[LocalizeExtension] Created binding with Path: '[{Key}]', Source: {LocalizationService.Instance != null}");

        return binding;
    }
}
