using AppZC.MgnDu.Core.Models.Plc;
using DiskSortMachine.APP.Attribute;
using ZC.DataStruct;
using ZC.Enums;

namespace DiskSortMachine.APP.Models.Plc;

/// <summary>
/// WE包装线PLC数据结构
/// DB1000 - 偏移量以字(Word)为单位，每个Word=2字节
/// </summary>
[DataStruct(Size = 150, OffsetUnit = 2, ByteFormat = ByteFormat.CDAB)]
public partial class WePlcDataStruct : IPlcAddressStruct
{
    // ========== 工位一 (DB1000.0-23) ==========
    
    [DataDisplay("工位一请求1", "DB1000.0")]
    [DataPoint(Offset = 0)]
    public short Station1Request1 { get; set; }
    
    [DataDisplay("工位一请求2", "DB1000.2")]
    [DataPoint(Offset = 1)]
    public short Station1Request2 { get; set; }
    
    [DataDisplay("工位一响应1", "DB1000.8")]
    [DataPoint(Offset = 4)]
    public short Station1Response1 { get; set; }
    
    [DataDisplay("工位一响应2", "DB1000.10")]
    [DataPoint(Offset = 5)]
    public short Station1Response2 { get; set; }
    
    // ========== 工位二 (DB1000.24-47) ==========
    
    [DataDisplay("工位二请求", "DB1000.24")]
    [DataPoint(Offset = 12)]
    public short Station2Request { get; set; }
    
    [DataDisplay("工位二MES请求1", "DB1000.26")]
    [DataPoint(Offset = 13)]
    public short Station2MesRequest1 { get; set; }
    
    [DataDisplay("工位二MES请求2", "DB1000.28")]
    [DataPoint(Offset = 14)]
    public short Station2MesRequest2 { get; set; }
    
    [DataDisplay("工位二响应", "DB1000.32")]
    [DataPoint(Offset = 16)]
    public short Station2Response { get; set; }
    
    [DataDisplay("工位二MES响应1", "DB1000.34")]
    [DataPoint(Offset = 17)]
    public short Station2MesResponse1 { get; set; }
    
    [DataDisplay("工位二MES响应2", "DB1000.36")]
    [DataPoint(Offset = 18)]
    public short Station2MesResponse2 { get; set; }
    
    // ========== 工位三 (DB1000.48-71) ==========
    
    [DataDisplay("工位三请求1", "DB1000.48")]
    [DataPoint(Offset = 24)]
    public short Station3Request1 { get; set; }
    
    [DataDisplay("工位三请求2", "DB1000.50")]
    [DataPoint(Offset = 25)]
    public short Station3Request2 { get; set; }
    
    [DataDisplay("工位三请求3", "DB1000.52")]
    [DataPoint(Offset = 26)]
    public short Station3Request3 { get; set; }
    
    [DataDisplay("工位三请求4", "DB1000.54")]
    [DataPoint(Offset = 27)]
    public short Station3Request4 { get; set; }
    
    [DataDisplay("工位三响应1", "DB1000.56")]
    [DataPoint(Offset = 28)]
    public short Station3Response1 { get; set; }
    
    [DataDisplay("工位三响应2", "DB1000.58")]
    [DataPoint(Offset = 29)]
    public short Station3Response2 { get; set; }
    
    [DataDisplay("工位三响应3", "DB1000.60")]
    [DataPoint(Offset = 30)]
    public short Station3Response3 { get; set; }
    
    [DataDisplay("工位三响应4", "DB1000.62")]
    [DataPoint(Offset = 31)]
    public short Station3Response4 { get; set; }
    
    // ========== A19侧边判断 (DB1000.72-83) ==========
    
    [DataDisplay("A19侧边请求1", "DB1000.72")]
    [DataPoint(Offset = 36)]
    public short A19SideRequest1 { get; set; }
    
    [DataDisplay("A19侧边请求2", "DB1000.76")]
    [DataPoint(Offset = 38)]
    public short A19SideRequest2 { get; set; }
    
    [DataDisplay("A19侧边响应1", "DB1000.80")]
    [DataPoint(Offset = 40)]
    public short A19SideResponse1 { get; set; }
    
    [DataDisplay("A19侧边响应2", "DB1000.82")]
    [DataPoint(Offset = 41)]
    public short A19SideResponse2 { get; set; }
    
    // ========== 心跳 (DB1000.144) ==========
    
    [DataDisplay("心跳", "DB1000.144")]
    [DataPoint(Offset = 72)]
    public short Heartbeat { get; set; }
    
    // ========== IPlcAddressStruct 接口实现 ==========
    
    public int DbBLock { get; set; } = 1000;
    public int Length { get; set; } = 150;
    public string DBAddrStr { get; set; } = "DB1000.0";
    
    // ========== 辅助方法 ==========
    
    /// <summary>
    /// 是否有工位一请求1
    /// </summary>
    public bool HasStation1Request1 => Station1Request1 == 1;
    
    /// <summary>
    /// 是否有工位一请求2
    /// </summary>
    public bool HasStation1Request2 => Station1Request2 == 1;
    
    /// <summary>
    /// 是否有工位二请求
    /// </summary>
    public bool HasStation2Request => Station2Request == 1;
    
    /// <summary>
    /// 是否有工位二MES请求1
    /// </summary>
    public bool HasStation2MesRequest1 => Station2MesRequest1 == 1;
    
    /// <summary>
    /// 是否有工位二MES请求2
    /// </summary>
    public bool HasStation2MesRequest2 => Station2MesRequest2 == 1;
    
    /// <summary>
    /// 是否有工位三请求1
    /// </summary>
    public bool HasStation3Request1 => Station3Request1 == 1;
    
    /// <summary>
    /// 是否有工位三请求2
    /// </summary>
    public bool HasStation3Request2 => Station3Request2 == 1;
    
    /// <summary>
    /// 是否有工位三请求3
    /// </summary>
    public bool HasStation3Request3 => Station3Request3 == 1;
    
    /// <summary>
    /// 是否有工位三请求4
    /// </summary>
    public bool HasStation3Request4 => Station3Request4 == 1;
    
    /// <summary>
    /// 是否有A19侧边请求1
    /// </summary>
    public bool HasA19SideRequest1 => A19SideRequest1 == 1;
    
    /// <summary>
    /// 是否有A19侧边请求2
    /// </summary>
    public bool HasA19SideRequest2 => A19SideRequest2 == 1;
}
