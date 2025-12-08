using DiskSortMachine.APP.Models.Enums;

namespace DiskSortMachine.APP.Models;

/// <summary>
/// 包裹信息实体
/// </summary>
public class PackageInfo
{
    /// <summary>
    /// 时间戳
    /// </summary>
    public DateTime Timestamp { get; set; } = DateTime.Now;
    
    /// <summary>
    /// 索引
    /// </summary>
    public int Index { get; set; }
    
    /// <summary>
    /// Bin号（档位号）
    /// </summary>
    public byte BinNumber { get; set; }
    
    /// <summary>
    /// 条码（UID）
    /// </summary>
    public string Barcode { get; set; } = string.Empty;
    
    /// <summary>
    /// 数量
    /// </summary>
    public byte Quantity { get; set; }
    
    /// <summary>
    /// 线别
    /// </summary>
    public string PipelineName { get; set; } = string.Empty;
    
    /// <summary>
    /// 侧边
    /// </summary>
    public string SideCode { get; set; } = string.Empty;
    
    /// <summary>
    /// 分流方向
    /// </summary>
    public FlowDirection Direction { get; set; }
    
    /// <summary>
    /// 工位类型
    /// </summary>
    public WorkStationType Station { get; set; }
    
    /// <summary>
    /// 生成唯一标识符（用于去重）
    /// </summary>
    public string GetUniqueId() => $"{Barcode}{PipelineName}{SideCode}";
    
    /// <summary>
    /// 转换为逗号分隔的字符串
    /// </summary>
    public string ToCommaSeparatedString() => 
        $"{BinNumber},{Quantity},{Barcode},{PipelineName},{SideCode}";
}
