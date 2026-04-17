using DiskSortMachine.APP.Services.Base.PlcClients;
using HslCommunication.ModBus;
using HslCommunication.Profinet.Omron;
using HslCommunication.Profinet.Siemens;
using HslCommunication.Profinet.Melsec;
using INET.Tools;

namespace DiskSortMachine.APP.Services.Base;

/// <summary>
/// PLC客户端工厂
/// 根据配置创建不同类型的PLC客户端
/// </summary>
public static class PlcClientFactory
{
    /// <summary>
    /// 创建PLC客户端
    /// </summary>
    public static IPlcClient CreatePlcClient(PlcType plcType, string ipAddress, int port, AppLogger? logger = null)
    {
        logger?.Info($"创建PLC客户端: Type={plcType}, IP={ipAddress}, Port={port}");
        
        return plcType switch
        {
            PlcType.SiemensS7_1200 => new SiemensPlcClient(SiemensPLCS.S1200, ipAddress, port),
            PlcType.SiemensS7_1500 => new SiemensPlcClient(SiemensPLCS.S1500, ipAddress, port),
            PlcType.SiemensS7_200 => new SiemensPlcClient(SiemensPLCS.S200, ipAddress, port),
            PlcType.SiemensS7_300 => new SiemensPlcClient(SiemensPLCS.S300, ipAddress, port),
            PlcType.SiemensS7_400 => new SiemensPlcClient(SiemensPLCS.S400, ipAddress, port),
            PlcType.SiemensS7_200Smart => new SiemensPlcClient(SiemensPLCS.S200Smart, ipAddress, port),
            PlcType.ModbusTcp => new ModbusPlcClient(ipAddress, port),
            PlcType.MelsecFxSerialOverTcp => new MelsecFxSerialOverTcpPlcClient(ipAddress, port),
            _ => throw new NotSupportedException($"不支持的PLC类型: {plcType}")
        };
    }
    
    /// <summary>
    /// 从字符串创建PLC客户端
    /// </summary>
    public static IPlcClient CreatePlcClient(string plcTypeString, string ipAddress, int port, AppLogger? logger = null)
    {
        if (Enum.TryParse<PlcType>(plcTypeString, true, out var plcType))
        {
            return CreatePlcClient(plcType, ipAddress, port, logger);
        }
        
        // 兼容旧的字符串格式
        var normalizedType = plcTypeString.ToUpper().Replace("-", "").Replace("_", "");
        
        return normalizedType switch
        {
            "S1200" => CreatePlcClient(PlcType.SiemensS7_1200, ipAddress, port, logger),
            "S1500" => CreatePlcClient(PlcType.SiemensS7_1500, ipAddress, port, logger),
            "S200" => CreatePlcClient(PlcType.SiemensS7_200, ipAddress, port, logger),
            "S300" => CreatePlcClient(PlcType.SiemensS7_300, ipAddress, port, logger),
            "S400" => CreatePlcClient(PlcType.SiemensS7_400, ipAddress, port, logger),
            "S200SMART" => CreatePlcClient(PlcType.SiemensS7_200Smart, ipAddress, port, logger),
            "MODBUS" or "MODBUSTCP" => CreatePlcClient(PlcType.ModbusTcp, ipAddress, port, logger),
            "OMRON" or "OMRONFINS" => CreatePlcClient(PlcType.OmronFins, ipAddress, port, logger),
            "MELSEC" or "MELSECMC" => CreatePlcClient(PlcType.MelsecMc, ipAddress, port, logger),
            "MELSECFXSERIALOVERTCP" or "FXSERIALOVERTCP" => CreatePlcClient(PlcType.MelsecFxSerialOverTcp, ipAddress, port, logger),
            _ => throw new NotSupportedException($"不支持的PLC类型字符串: {plcTypeString}")
        };
    }
}

/// <summary>
/// PLC类型枚举
/// </summary>
public enum PlcType
{
    /// <summary>
    /// 西门子S7-1200
    /// </summary>
    SiemensS7_1200,
    
    /// <summary>
    /// 西门子S7-1500
    /// </summary>
    SiemensS7_1500,
    
    /// <summary>
    /// 西门子S7-200
    /// </summary>
    SiemensS7_200,
    
    /// <summary>
    /// 西门子S7-300
    /// </summary>
    SiemensS7_300,
    
    /// <summary>
    /// 西门子S7-400
    /// </summary>
    SiemensS7_400,
    
    /// <summary>
    /// 西门子S7-200Smart
    /// </summary>
    SiemensS7_200Smart,
    
    /// <summary>
    /// Modbus TCP
    /// </summary>
    ModbusTcp,
    
    /// <summary>
    /// 欧姆龙Fins
    /// </summary>
    OmronFins,
    
    /// <summary>
    /// 三菱MC协议
    /// </summary>
    MelsecMc,

    /// <summary>
    /// 三菱 FX 串口转网口（SerialOverTcp）
    /// </summary>
    MelsecFxSerialOverTcp
}
