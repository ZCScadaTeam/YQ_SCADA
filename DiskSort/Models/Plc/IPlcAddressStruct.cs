namespace AppZC.MgnDu.Core.Models.Plc;

public interface IPlcAddressStruct
{
    public int DbBLock { get; set; }
    
    public int Length { get; set; }
    
    public string DBAddrStr { get; set; }
}