namespace DiskSortMachine.APP.Services.Business.ScrewData;

/// <summary>
/// 螺丝枪结果数据
/// </summary>
public class ScrewDataDto
{
    /// <summary>螺丝枪/CSV 无数据时写入追溯与界面用的占位（扭矩、角度记为 0）。</summary>
    public static ScrewDataDto MissingGunReading { get; } = new()
    {
        TorqueValue = "0",
        LockAngle = "0",
        CurrentTime = "",
    };

    /// <summary>
    /// 扭矩值
    /// </summary>
    public string TorqueValue { get; set; } = string.Empty;

    /// <summary>
    /// 锁紧角度
    /// </summary>
    public string LockAngle { get; set; } = string.Empty;

    /// <summary>
    /// 当前时间
    /// </summary>
    public string CurrentTime { get; set; } = string.Empty;
}
