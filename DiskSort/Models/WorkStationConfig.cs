namespace DiskSortMachine.APP.Models;

/// <summary>
/// 工位配置
/// </summary>
public class WorkStationConfig
{
    /// <summary>
    /// 工位名称
    /// </summary>
    public string Name { get; set; } = string.Empty;
    
    /// <summary>
    /// PLC请求地址
    /// </summary>
    public string RequestAddress { get; set; } = string.Empty;
    
    /// <summary>
    /// PLC响应地址
    /// </summary>
    public string ResponseAddress { get; set; } = string.Empty;
    
    /// <summary>
    /// RFID起始偏移量
    /// </summary>
    public int RfidOffset { get; set; }
    
    /// <summary>
    /// RFID读取长度
    /// </summary>
    public int RfidLength { get; set; } = 100;
    
    /// <summary>
    /// 档位号偏移
    /// </summary>
    public int GearOffset { get; set; }
    
    /// <summary>
    /// 数量偏移
    /// </summary>
    public int QuantityOffset { get; set; }
    
    /// <summary>
    /// 条码偏移
    /// </summary>
    public int BarcodeOffset { get; set; }
    
    /// <summary>
    /// 条码长度
    /// </summary>
    public int BarcodeLength { get; set; } = 10;
    
    /// <summary>
    /// 线别偏移
    /// </summary>
    public int LineOffset { get; set; }
    
    /// <summary>
    /// 侧边偏移
    /// </summary>
    public int SideOffset { get; set; }
}
