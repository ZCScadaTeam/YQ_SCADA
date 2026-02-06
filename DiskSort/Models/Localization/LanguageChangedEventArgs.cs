namespace DiskSortMachine.APP.Models.Localization;

/// <summary>
/// 语言切换事件参数
/// </summary>
public class LanguageChangedEventArgs : EventArgs
{
    /// <summary>
    /// 切换前的语言
    /// </summary>
    public Language OldLanguage { get; }
    
    /// <summary>
    /// 切换后的语言
    /// </summary>
    public Language NewLanguage { get; }
    
    /// <summary>
    /// 构造函数
    /// </summary>
    /// <param name="oldLanguage">切换前的语言</param>
    /// <param name="newLanguage">切换后的语言</param>
    public LanguageChangedEventArgs(Language oldLanguage, Language newLanguage)
    {
        OldLanguage = oldLanguage;
        NewLanguage = newLanguage;
    }
}
