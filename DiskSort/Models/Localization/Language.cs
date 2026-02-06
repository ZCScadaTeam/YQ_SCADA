using System.ComponentModel;
using System.ComponentModel.DataAnnotations;

namespace DiskSortMachine.APP.Models.Localization;

/// <summary>
/// 支持的语言枚举
/// </summary>
public enum Language
{
    /// <summary>
    /// 中文简体
    /// </summary>
    [Description("zh-CN")]
    [Display(Name = "中文")]
    ChineseSimplified = 0,
    
    /// <summary>
    /// 英文
    /// </summary>
    [Description("en-US")]
    [Display(Name = "English")]
    English = 1,
    
    /// <summary>
    /// 泰语
    /// </summary>
    [Description("th-TH")]
    [Display(Name = "ไทย")]
    Thai = 2,
    
    /// <summary>
    /// 马来语
    /// </summary>
    [Description("ms-MY")]
    [Display(Name = "Bahasa Melayu")]
    Malay = 3
}
