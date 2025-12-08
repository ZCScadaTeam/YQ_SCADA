using AppZC.MgnDu.Core.Models.Plc;
using DiskSortMachine.APP.Attribute;
using ZC.DataStruct;
using ZC.Enums;

namespace DiskSortMachine.APP.Models.Plc;

/// <summary>
/// 自动收包机PLC数据结构
/// DB1001 - 偏移量以字(Word)为单位，每个Word=2字节
/// </summary>
[DataStruct(Size = 800, OffsetUnit = 2, ByteFormat = ByteFormat.CDAB)]
public partial class AutoPlcDataStruct : IPlcAddressStruct
{
    // ========== 工位1和工位2请求响应 (DB1001.0-15) ==========
    
    [DataDisplay("工位1请求标志", "DB1001.0")]
    [DataPoint(Offset = 0)]
    public int Station1RequestFlag { get; set; }
    
    [DataDisplay("工位2请求标志", "DB1001.4")]
    [DataPoint(Offset = 2)]
    public int Station2RequestFlag { get; set; }
    
    [DataDisplay("工位1响应", "DB1001.8")]
    [DataPoint(Offset = 4)]
    public int Station1Response { get; set; }
    
    [DataDisplay("工位2响应", "DB1001.12")]
    [DataPoint(Offset = 6)]
    public int Station2Response { get; set; }
    
    // ========== MES打印请求 (DB1001.528-795) ==========
    
    [DataDisplay("MES打印请求标志", "DB1001.528")]
    [DataPoint(Offset = 264)]  // 528/2 = 264
    public int MesPrintRequestFlag { get; set; }
    
    [DataDisplay("MES打印响应", "DB1001.532")]
    [DataPoint(Offset = 266)]  // 532/2 = 266
    public int MesPrintResponse { get; set; }
    
    // ========== NG请求 (DB1001.792-1063) ==========
    
    [DataDisplay("NG请求标志", "DB1001.792")]
    [DataPoint(Offset = 396)]  // 792/2 = 396
    public int NgRequestFlag { get; set; }
    
    [DataDisplay("NG响应", "DB1001.796")]
    [DataPoint(Offset = 398)]  // 796/2 = 398
    public int NgResponse { get; set; }
    
    // ========== 扫码结果 (DB1001.1064-1323) ==========
    
    [DataDisplay("扫码结果标志", "DB1001.1064")]
    [DataPoint(Offset = 532)]  // 1064/2 = 532
    public int ScanResultFlag { get; set; }
    
    [DataDisplay("扫码响应", "DB1001.1316")]
    [DataPoint(Offset = 658)]  // 1316/2 = 658
    public int ScanResponse { get; set; }
    
    [DataDisplay("心跳", "DB1001.1320")]
    [DataPoint(Offset = 660)]  // 1320/2 = 660
    public int Heartbeat { get; set; }
    
    // ========== IPlcAddressStruct 接口实现 ==========
    
    public int DbBLock { get; set; } = 1001;
    public int Length { get; set; } = 800;
    public string DBAddrStr { get; set; } = "DB1001.0";
    
    // ========== 辅助方法 ==========
    
    /// <summary>
    /// 是否有工位1请求
    /// </summary>
    public bool HasStation1Request => Station1RequestFlag == 1;
    
    /// <summary>
    /// 是否有工位2请求
    /// </summary>
    public bool HasStation2Request => Station2RequestFlag == 1;
    
    /// <summary>
    /// 是否有MES打印请求
    /// </summary>
    public bool HasMesPrintRequest => MesPrintRequestFlag == 1;
    
    /// <summary>
    /// 是否有NG请求
    /// </summary>
    public bool HasNgRequest => NgRequestFlag == 1;
}
