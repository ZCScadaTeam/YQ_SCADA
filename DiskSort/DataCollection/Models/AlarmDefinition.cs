namespace DiskSort.DataCollection.Models;

/// <summary>
/// 报警定义模型
/// 从Excel配置文件加载的报警配置信息
/// </summary>
public class AlarmDefinition
{
    /// <summary>
    /// 自定义格式地址 (例如: "DBnBit-1900000")
    /// </summary>
    public string CustomAddress { get; set; } = string.Empty;

    /// <summary>
    /// 解析后的西门子地址
    /// </summary>
    public SiemensAddress? ParsedAddress { get; set; }

    /// <summary>
    /// 报警描述
    /// </summary>
    public string Description { get; set; } = string.Empty;

    /// <summary>
    /// 报警级别 (1-严重, 2-警告, 3-提示)
    /// </summary>
    public int Level { get; set; }

    /// <summary>
    /// 报警类别 (例如: "机械故障", "通信异常", "传感器故障")
    /// </summary>
    public string Category { get; set; } = string.Empty;

    /// <summary>
    /// 报警代码 (用于MES上传，如果未指定则使用地址)
    /// </summary>
    public string AlarmCode { get; set; } = string.Empty;

    /// <summary>
    /// MES报警ID (用于MES上传的AlarmId字段)
    /// </summary>
    public string AlarmId { get; set; } = string.Empty;

    /// <summary>
    /// 所属PLC名称
    /// </summary>
    public string PlcName { get; set; } = string.Empty;

    /// <summary>
    /// Excel行号 (用于错误追踪)
    /// </summary>
    public int RowNumber { get; set; }

    public override string ToString()
    {
        return $"[{PlcName}] {CustomAddress} - {Description} (级别:{Level}, 类别:{Category})";
    }
}
