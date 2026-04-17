namespace DiskSortMachine.APP.Services.Business.ScrewData;

/// <summary>
/// 螺丝枪结果数据
/// </summary>
public class ScrewDataDto
{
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
