namespace DiskSortMachine.APP.Models.Enums;

/// <summary>
/// 分流方向枚举
/// </summary>
public enum FlowDirection
{
    /// <summary>
    /// 未知方向
    /// </summary>
    Unknown = 0,
    
    /// <summary>
    /// 直流（Straight）
    /// </summary>
    Straight = 1,
    
    /// <summary>
    /// 侧流（Side）
    /// </summary>
    Side = 2,
    
    /// <summary>
    /// 直流（Direct，兼容旧代码）
    /// </summary>
    Direct = 1
}
