using System;
using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DiskSortMachine.APP.Models.Localization;

namespace DiskSortMachine.APP.Views.Dialogs;

/// <summary>
/// 语言选择对话框的ViewModel
/// </summary>
public partial class LanguageSelectionDialogViewModel : ViewModelBase
{
    [ObservableProperty]
    private ObservableCollection<LanguageOption> _languages;
    
    [ObservableProperty]
    private LanguageOption? _selectedLanguage;
    
    public Action<Language?>? CloseAction;
    
    public LanguageSelectionDialogViewModel()
    {
        // 初始化语言选项列表
        _languages = new ObservableCollection<LanguageOption>
        {
            new LanguageOption(Language.ChineseSimplified, "中文", "简体中文"),
            new LanguageOption(Language.English, "English", "English"),
            new LanguageOption(Language.Thai, "ไทย", "ภาษาไทย"),
            new LanguageOption(Language.Malay, "Bahasa Melayu", "Bahasa Melayu")
        };
        
        // 默认选择第一个
        _selectedLanguage = _languages[0];
    }
    
    /// <summary>
    /// 设置当前语言（用于高亮显示）
    /// </summary>
    public void SetCurrentLanguage(Language currentLanguage)
    {
        var option = _languages.FirstOrDefault(l => l.Language == currentLanguage);
        if (option != null)
        {
            SelectedLanguage = option;
        }
    }
    
    [RelayCommand]
    private void Confirm()
    {
        CloseAction?.Invoke(SelectedLanguage?.Language);
    }
    
    [RelayCommand]
    private void Cancel()
    {
        CloseAction?.Invoke(null);
    }
}

/// <summary>
/// 语言选项数据模型
/// </summary>
public class LanguageOption
{
    public Language Language { get; }
    public string DisplayName { get; }
    public string NativeName { get; }
    
    public LanguageOption(Language language, string displayName, string nativeName)
    {
        Language = language;
        DisplayName = displayName;
        NativeName = nativeName;
    }
}
