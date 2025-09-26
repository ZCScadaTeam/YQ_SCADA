namespace DiskSortMachine.APP.Models.Plc;

public static class PlcWriteAddr
{
    public static string SubCount = "4006";
    
    
    public static string HeartToPLC = "4000";
    
    public static string PlcPartNo = "4004";
    
    public static string SubFinish = "4008";
    
    /// <summary>
    /// 上位机允许生产信号
    /// </summary>
    public static string AllowStart = "4012";
    
    public static string MasterCount = "4016";
    
    
    /// <summary>
    /// 母盘卷料回收信号
    /// 需要回收写1
    /// 不回收写2
    /// </summary>
    public static string MasterRecycle = "4050";
    
}