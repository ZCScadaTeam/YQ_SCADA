namespace DiskSortMachine.APP.Models;

/// <summary>
/// 扫码结果
/// </summary>
public class ScanResult
{
    /// <summary>
    /// 是否成功
    /// </summary>
    public bool Success { get; set; }

    /// <summary>
    /// 扫码数据
    /// </summary>
    public string? Data { get; set; }

    /// <summary>
    /// 错误消息
    /// </summary>
    public string? ErrorMessage { get; set; }

    /// <summary>
    /// 扫码时间戳
    /// </summary>
    public DateTime Timestamp { get; set; }

    /// <summary>
    /// 创建成功结果
    /// </summary>
    public static ScanResult CreateSuccess(string data)
    {
        return new ScanResult
        {
            Success = true,
            Data = data,
            Timestamp = DateTime.Now
        };
    }

    /// <summary>
    /// 创建失败结果
    /// </summary>
    public static ScanResult CreateFailure(string errorMessage)
    {
        return new ScanResult
        {
            Success = false,
            ErrorMessage = errorMessage,
            Timestamp = DateTime.Now
        };
    }
}
