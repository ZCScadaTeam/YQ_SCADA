namespace DiskSortMachine.APP.DataCollection.Models;

/// <summary>
/// 报警上传请求（内部队列使用）
/// </summary>
public class AlarmUploadRequest
{
    /// <summary>
    /// 报警记录ID
    /// </summary>
    public int AlarmRecordId { get; set; }

    /// <summary>
    /// PLC名称
    /// </summary>
    public string PlcName { get; set; } = string.Empty;

    /// <summary>
    /// 设备ID（用于MES上传）
    /// </summary>
    public string DeviceId { get; set; } = string.Empty;

    /// <summary>
    /// 报警代码
    /// </summary>
    public string AlarmCode { get; set; } = string.Empty;

    /// <summary>
    /// 报警描述
    /// </summary>
    public string Description { get; set; } = string.Empty;

    /// <summary>
    /// MES报警ID（用于MES上传的AlarmId字段）
    /// </summary>
    public string AlarmId { get; set; } = string.Empty;

    /// <summary>
    /// 时间戳
    /// </summary>
    public DateTime Timestamp { get; set; }

    /// <summary>
    /// 是否激活（true=报警发生，false=报警解除）
    /// </summary>
    public bool IsActive { get; set; }

    /// <summary>
    /// 重试次数
    /// </summary>
    public int RetryCount { get; set; }

    /// <summary>
    /// 创建时间
    /// </summary>
    public DateTime CreateTime { get; set; } = DateTime.Now;
}
