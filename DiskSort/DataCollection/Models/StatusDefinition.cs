using DiskSort.DataCollection.Models;

namespace DiskSortMachine.APP.DataCollection.Models;

/// <summary>
/// 设备状态定义
/// </summary>
public class StatusDefinition
{
    /// <summary>
    /// 状态名称
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// 自定义地址格式 (DBnBit-XXYYZZ)
    /// </summary>
    public string CustomAddress { get; set; } = string.Empty;

    /// <summary>
    /// 解析后的西门子地址
    /// </summary>
    public SiemensAddress? ParsedAddress { get; set; }

    /// <summary>
    /// 数据类型 (bool, int, float, string)
    /// </summary>
    public string DataType { get; set; } = "bool";

    /// <summary>
    /// 字符串类型的长度（仅当DataType为string时有效）
    /// </summary>
    public int StringLength { get; set; } = 0;

    /// <summary>
    /// 描述
    /// </summary>
    public string Description { get; set; } = string.Empty;

    /// <summary>
    /// 是否启用
    /// </summary>
    public bool Enabled { get; set; } = true;
}
