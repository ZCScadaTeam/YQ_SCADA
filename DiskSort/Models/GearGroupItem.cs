using CommunityToolkit.Mvvm.ComponentModel;

namespace DiskSortMachine.APP.Models;

/// <summary>
/// 档位分组项模型
/// 用于分组选择功能，每组包含5个连续的档位号
/// </summary>
public partial class GearGroupItem : ObservableObject
{
    /// <summary>
    /// 分组索引（0-20，共21组）
    /// </summary>
    public int GroupIndex { get; set; }
    
    /// <summary>
    /// 起始档位号
    /// </summary>
    public int StartGear => GroupIndex * 5 + 1;
    
    /// <summary>
    /// 结束档位号
    /// </summary>
    public int EndGear => (GroupIndex + 1) * 5;
    
    /// <summary>
    /// 显示文本
    /// </summary>
    public string DisplayText => $"{StartGear}-{EndGear}";
    
    /// <summary>
    /// 是否选中
    /// </summary>
    [ObservableProperty]
    private bool _isChecked;
}
