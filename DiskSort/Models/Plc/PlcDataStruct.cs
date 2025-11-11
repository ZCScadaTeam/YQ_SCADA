using AppZC.MgnDu.Core.Models.Plc;
using DiskSortMachine.APP.Attribute;
using ZC.DataStruct;
using ZC.Enums;

namespace DiskSortMachine.APP.Models.Plc;

[DataStruct(Size = 24, OffsetUnit = 2, ByteFormat = ByteFormat.CDAB)]
public partial class PlcDataStruct:IPlcAddressStruct
{
    [DataDisplay("上位机心跳","4000")]
    
    [DataPoint(Offset = 0)]
    public short PcHeart { get; set; }
     
    [DataDisplay("plc心跳","4001")]
    [DataPoint(Offset = 1)]
    public short PlcHeart { get; set; }
    
    [DataDisplay("产品料号", "4004", "告诉plc产品料号地址")]
    [DataPoint(Offset = 4)]
    public short PlcPartNo { get; set; }
    
    [DataDisplay("子盘数量","4006")]
    [DataPoint(Offset = 6)]
    public short PlateCount { get; set; }
    
    [DataDisplay("子盘完成信号","4008")]
    [DataPoint(Offset = 8)]
    public short SubFinishSignal { get; set; }
    
    [DataDisplay("plc状态","4010")]
    [DataPoint(Offset = 10)]
    public short PlcState { get; set; }
        
    [DataDisplay("上位机允许开始","4012")]
    [DataPoint(Offset = 12)]
    public short AllowStart { get; set; }
        
    [DataDisplay("Plc完成子盘数量","4014")]
    [DataPoint(Offset = 14)]
    public short PlcSubFinishCount { get; set; }
    
    [DataDisplay("母盘当前数量","4016")]
    [DataPoint(Offset = 16)]
    public short MasterCount { get; set; }
    
    [DataDisplay("母盘感应有料","4018")]
    [DataPoint(Offset = 18)]
    public short MasterExist { get; set; }
    
    
    public bool IsMasterExist => MasterExist==1;
    
    [DataDisplay("子盘感应有料","4020")]
    [DataPoint(Offset = 20)]
    public short SubExist { get; set; }
    
    
    [DataDisplay("当前完成数量","4022")]
    [DataPoint(Offset = 22)]
    public float CurFinishCount { get; set; }
    
    public int DbBLock { get; set; }
    public int Length { get; set; }
    public string DBAddrStr { get; set; } = "4000";
}

public enum PlcStateEnum:short
{
    None=0,
    Waiting=1,
    Warning=2,
    Running=3,
}


[Flags]
public enum EnumByteFlag : byte
{
    B0=(1<<0),
    B1=(1<<1),
    B2=(1<<2),
    B3=(1<<3),
    B4=(1<<4),
    B5=(1<<5),
    B6=(1<<6),
    B7=(1<<7),
}