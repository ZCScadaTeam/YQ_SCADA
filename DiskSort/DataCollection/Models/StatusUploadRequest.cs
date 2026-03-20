namespace DiskSortMachine.APP.DataCollection.Models;

/// <summary>
/// 设备状态上传请求
/// </summary>
public class StatusUploadRequest
{
    /// <summary>
    /// PLC名称
    /// </summary>
    public string PlcName { get; set; } = string.Empty;

    /// <summary>
    /// 制程编号（MES: procId）
    /// </summary>
    public string ProcId { get; set; } = string.Empty;

    /// <summary>
    /// 设备编号（MES: eqptId）
    /// </summary>
    public string EqptId { get; set; } = string.Empty;

    /// <summary>
    /// 设备状态（MES: eqptStat）
    /// </summary>
    public string EqptStat { get; set; } = string.Empty;

    /// <summary>
    /// 设备状态原始int值（用于排查）
    /// </summary>
    public int? RawEqptStat { get; set; }

    /// <summary>
    /// PLC IP地址
    /// </summary>
    public string PlcIpAddress { get; set; } = string.Empty;

    /// <summary>
    /// 采集时间戳
    /// </summary>
    public DateTime Timestamp { get; set; }

    /// <summary>
    /// 重试次数
    /// </summary>
    public int RetryCount { get; set; }
}
