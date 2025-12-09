using DiskSortMachine.APP.Models.Enums;

namespace DiskSortMachine.APP.Models;

/// <summary>
/// 档位配置项模型
/// </summary>
public class GearMappingItem
{
    /// <summary>
    /// 档位号（1-105）
    /// </summary>
    public byte GearNumber { get; set; }
    
    /// <summary>
    /// 流向方向
    /// </summary>
    public FlowDirection Direction { get; set; }
    
    /// <summary>
    /// 所属工位
    /// </summary>
    public string Workstation { get; set; } = string.Empty;
    
    /// <summary>
    /// 显示文本
    /// </summary>
    public string DisplayText => $"挡位 {GearNumber}: {DirectionText}";
    
    /// <summary>
    /// 方向文本
    /// </summary>
    public string DirectionText => Direction switch
    {
        FlowDirection.Straight => "直流",
        FlowDirection.Side => "侧流",
        FlowDirection.Unknown => "未知",
        _ => "未知"
    };
}
