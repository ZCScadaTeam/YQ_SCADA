using HslCommunication;
using HslCommunication.Core;
using HslCommunication.ModBus;

namespace DiskSortMachine.APP.Services.Base.PlcClients;

/// <summary>
/// Modbus TCP PLC客户端适配器
/// 包装HslCommunication的ModbusTcpNet类
/// </summary>
public class ModbusPlcClient : ModbusTcpNet,IPlcClient
{
    private readonly ModbusTcpNet _client;

    public ModbusPlcClient()
    {
        _client = this;
    }

    public ModbusPlcClient(string ipAddress, int port = 502, byte station = 0x01)
    {
        _client = new ModbusTcpNet(ipAddress, port, station);
    }

    #region IPlcClient Properties

    public string IpAddress
    {
        get => _client.IpAddress;
        set => _client.IpAddress = value;
    }

    public int Port
    {
        get => _client.Port;
        set => _client.Port = value;
    }

    public int ReceiveTimeOut
    {
        get => _client.ReceiveTimeOut;
        set => _client.ReceiveTimeOut = value;
    }

    public int ConnectTimeOut
    {
        get => _client.ConnectTimeOut;
        set => _client.ConnectTimeOut = value;
    }

    public bool IsConnected { get; set; }

    public DataFormat DataFormat
    {
        get => _client.DataFormat;
        set => _client.DataFormat = value;
    }

    public bool IsSocketError => IsSocketError;

    #endregion

    #region Modbus Specific Properties

    /// <summary>
    /// Modbus站号
    /// </summary>
    public byte Station
    {
        get => _client.Station;
        set => _client.Station = value;
    }

    #endregion

    #region Connection Methods

    public OperateResult ConnectServer()
    {
        return _client.ConnectServer();
    }

    public OperateResult ConnectClose()
    {
        return _client.ConnectClose();
    }

    #endregion

    #region Read Methods

    public OperateResult<byte[]> Read(string address, ushort length)
    {
        return _client.Read(address, length);
    }

    public Task<OperateResult<byte[]>> ReadAsync(string address, ushort length)
    {
        return _client.ReadAsync(address, length);
    }

    public OperateResult<short> ReadInt16(string address)
    {
        return _client.ReadInt16(address);
    }

    public Task<OperateResult<short>> ReadInt16Async(string address)
    {
        return _client.ReadInt16Async(address);
    }

    public OperateResult<ushort> ReadUInt16(string address)
    {
        return _client.ReadUInt16(address);
    }

    public Task<OperateResult<ushort>> ReadUInt16Async(string address)
    {
        return _client.ReadUInt16Async(address);
    }

    public OperateResult<int> ReadInt32(string address)
    {
        return _client.ReadInt32(address);
    }

    public Task<OperateResult<int>> ReadInt32Async(string address)
    {
        return _client.ReadInt32Async(address);
    }

    public OperateResult<uint> ReadUInt32(string address)
    {
        return _client.ReadUInt32(address);
    }

    public Task<OperateResult<uint>> ReadUInt32Async(string address)
    {
        return _client.ReadUInt32Async(address);
    }

    public OperateResult<float> ReadFloat(string address)
    {
        return _client.ReadFloat(address);
    }

    public Task<OperateResult<float>> ReadFloatAsync(string address)
    {
        return _client.ReadFloatAsync(address);
    }

    public OperateResult<double> ReadDouble(string address)
    {
        return _client.ReadDouble(address);
    }

    public Task<OperateResult<double>> ReadDoubleAsync(string address)
    {
        return _client.ReadDoubleAsync(address);
    }

    public OperateResult<string> ReadString(string address, ushort length)
    {
        return _client.ReadString(address, length);
    }

    public Task<OperateResult<string>> ReadStringAsync(string address, ushort length)
    {
        return _client.ReadStringAsync(address, length);
    }

    public OperateResult<bool> ReadBool(string address)
    {
        return _client.ReadBool(address);
    }

    public Task<OperateResult<bool>> ReadBoolAsync(string address)
    {
        return _client.ReadBoolAsync(address);
    }

    public OperateResult<bool[]> ReadBool(string address, ushort length)
    {
        return _client.ReadBool(address, length);
    }

    public Task<OperateResult<bool[]>> ReadBoolAsync(string address, ushort length)
    {
        return _client.ReadBoolAsync(address, length);
    }

    #endregion

    #region Write Methods

    public OperateResult Write(string address, byte[] value)
    {
        return _client.Write(address, value);
    }

    public Task<OperateResult> WriteAsync(string address, byte[] value)
    {
        return _client.WriteAsync(address, value);
    }

    public OperateResult Write(string address, short value)
    {
        return _client.Write(address, value);
    }

    public Task<OperateResult> WriteAsync(string address, short value)
    {
        return _client.WriteAsync(address, value);
    }

    public OperateResult Write(string address, ushort value)
    {
        return _client.Write(address, value);
    }

    public Task<OperateResult> WriteAsync(string address, ushort value)
    {
        return _client.WriteAsync(address, value);
    }

    public OperateResult Write(string address, int value)
    {
        return _client.Write(address, value);
    }

    public Task<OperateResult> WriteAsync(string address, int value)
    {
        return _client.WriteAsync(address, value);
    }

    public OperateResult Write(string address, uint value)
    {
        return _client.Write(address, value);
    }

    public Task<OperateResult> WriteAsync(string address, uint value)
    {
        return _client.WriteAsync(address, value);
    }

    public OperateResult Write(string address, float value)
    {
        return _client.Write(address, value);
    }

    public Task<OperateResult> WriteAsync(string address, float value)
    {
        return _client.WriteAsync(address, value);
    }

    public OperateResult Write(string address, double value)
    {
        return _client.Write(address, value);
    }

    public Task<OperateResult> WriteAsync(string address, double value)
    {
        return _client.WriteAsync(address, value);
    }

    public OperateResult Write(string address, string value)
    {
        return _client.Write(address, value);
    }

    public Task<OperateResult> WriteAsync(string address, string value)
    {
        return _client.WriteAsync(address, value);
    }

    public OperateResult Write(string address, bool value)
    {
        return _client.Write(address, value);
    }

    public Task<OperateResult> WriteAsync(string address, bool value)
    {
        return _client.WriteAsync(address, value);
    }

    public OperateResult Write(string address, float[] values)
    {
        return _client.Write(address, values);
    }

    public Task<OperateResult> WriteAsync(string address, float[] values)
    {
        return _client.WriteAsync(address, values);
    }

    public OperateResult Write(string address, ushort[] value)
    {
        return _client.Write(address, value);
    }

    public Task<OperateResult> WriteAsync(string address, ushort[] value)
    {
        return _client.WriteAsync(address, value);
    }

    #endregion

    #region IDisposable

    public void Dispose()
    {
        _client?.Dispose();
    }

    #endregion

    /// <summary>
    /// 获取底层HSL客户端实例（用于特殊场景）
    /// </summary>
    public ModbusTcpNet GetNativeClient() => _client;
}
