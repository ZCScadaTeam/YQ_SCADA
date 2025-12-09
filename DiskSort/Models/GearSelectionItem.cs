using CommunityToolkit.Mvvm.ComponentModel;

namespace DiskSortMachine.APP.Models;

/// <summary>
/// 档位选择项模型
/// </summary>
public partial class GearSelectionItem : ObservableObject
{
    /// <summary>
    /// 档位号
    /// </summary>
    public byte GearNumber { get; set; }
    
    /// <summary>
    /// 是否选中
    /// </summary>
    [ObservableProperty]
    private bool _isSelected;
    
    /// <summary>
    /// 显示文本
    /// </summary>
    public string DisplayText => GearNumber.ToString();
}
