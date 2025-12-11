namespace DiskSortMachine.APP.Models;

/// <summary>
/// 统计数据模型（用于持久化）
/// </summary>
public class StatisticsData
{
    /// <summary>
    /// 最后更新时间
    /// </summary>
    public DateTime LastUpdated { get; set; } = DateTime.Now;

    /// <summary>
    /// 分流线统计
    /// </summary>
    public FlowLineStats FlowLine { get; set; } = new();

    /// <summary>
    /// 收包机统计
    /// </summary>
    public PackageMachineStats PackageMachine { get; set; } = new();

    /// <summary>
    /// 扫码枪统计
    /// </summary>
    public ScannerStats Scanner { get; set; } = new();

    /// <summary>
    /// NG RFID统计
    /// </summary>
    public NgRfidStats NgRfid { get; set; } = new();
}

/// <summary>
/// 分流线统计数据
/// </summary>
public class FlowLineStats
{
    public int TodayTotalCount { get; set; }
    public int TodayLeftCount { get; set; }
    public int TodayRightCount { get; set; }
    public int TodayStraightCount { get; set; }
    public int FlowRecordIndex { get; set; }
}

/// <summary>
/// 收包机统计数据
/// </summary>
public class PackageMachineStats
{
    public int TodayProcessedCount { get; set; }
    public int TodaySuccessCount { get; set; }
    public int TodayFailCount { get; set; }
    public int MesRecordIndex { get; set; }
}

/// <summary>
/// 扫码枪统计数据
/// </summary>
public class ScannerStats
{
    public int TodayScanCount { get; set; }
    public int TodaySuccessCount { get; set; }
    public int TodayFailCount { get; set; }
    public int ScanRecordIndex { get; set; }
}

/// <summary>
/// NG RFID统计数据
/// </summary>
public class NgRfidStats
{
    public int TodayNgCount { get; set; }
    public int TodaySuccessCount { get; set; }
    public int TodayFailCount { get; set; }
    public int NgRecordIndex { get; set; }
}
