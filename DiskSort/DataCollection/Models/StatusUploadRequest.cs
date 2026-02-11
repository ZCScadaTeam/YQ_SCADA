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
    /// 设备ID（用于MES上传）
    /// </summary>
    public string DeviceId { get; set; } = string.Empty;

    /// <summary>
    /// PLC IP地址
    /// </summary>
    public string PlcIpAddress { get; set; } = string.Empty;

    /// <summary>
    /// 状态数据字典 (状态名称 -> 状态值)
    /// </summary>
    public Dictionary<string, object> StatusData { get; set; } = new();

    /// <summary>
    /// 采集时间戳
    /// </summary>
    public DateTime Timestamp { get; set; }

    /// <summary>
    /// 重试次数
    /// </summary>
    public int RetryCount { get; set; }
}
