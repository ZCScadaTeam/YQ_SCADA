namespace DiskSortMachine.APP.Models;

/// <summary>单颗螺丝扭矩/角度（持久化与界面共用）</summary>
public sealed class ScrewShotData
{
    public int Index { get; set; }
    public string Torque { get; set; } = "";
    public string Angle { get; set; } = "";
    public string Time { get; set; } = "";
}
