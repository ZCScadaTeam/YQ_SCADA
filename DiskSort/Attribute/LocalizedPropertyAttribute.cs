namespace DiskSortMachine.APP.Attribute;

/// <summary>
/// 标记需要多语言支持的属性
/// 用于在语言切换时自动更新属性值
/// </summary>
[AttributeUsage(AttributeTargets.Property, AllowMultiple = false, Inherited = true)]
public class LocalizedPropertyAttribute : System.Attribute
{
    /// <summary>
    /// 翻译键
    /// </summary>
    public string TranslationKey { get; }
    
    /// <summary>
    /// 构造函数
    /// </summary>
    /// <param name="translationKey">翻译键，用于从LocalizationService获取翻译文本</param>
    public LocalizedPropertyAttribute(string translationKey)
    {
        TranslationKey = translationKey;
    }
}
