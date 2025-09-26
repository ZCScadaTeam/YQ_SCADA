namespace AppZC.MgnDu.Core.Models.Plc;

public static class PLCAddrManager<T> where T : IPlcAddressStruct,new() 
{
    public static string GetStartAddr()
    {
        return new T().DBAddrStr;
    }
}