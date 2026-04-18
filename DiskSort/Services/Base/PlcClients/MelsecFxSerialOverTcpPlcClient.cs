using HslCommunication;
using HslCommunication.Profinet.Melsec;

namespace DiskSortMachine.APP.Services.Base.PlcClients;

/// <summary>
/// 三菱 FX 串口转网口（Serial Over TCP）PLC 客户端适配器
/// </summary>
public class MelsecFxSerialOverTcpPlcClient : IPlcClient
{
    public readonly MelsecFxSerialOverTcp _client;

    public MelsecFxSerialOverTcpPlcClient(string ipAddress, int port)
    {
        _client = new MelsecFxSerialOverTcp(ipAddress, port);
        _client.ByteTransform.IsStringReverseByteWord = false;
        _client.SetPersistentConnection();
        _client.ByteTransform.IsStringReverseByteWord = false;
    }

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

    public bool IsConnected { get; set; }

    public int ReceiveTimeOut
    {
        get => _client.ReceiveTimeOut;
        set => _client.ReceiveTimeOut = value;
    }

    public OperateResult ConnectServer()
    {
        _client.ByteTransform.IsStringReverseByteWord = false;
        var result = _client.ConnectServer();
        _client.ByteTransform.IsStringReverseByteWord = false;
        IsConnected = result.IsSuccess;
        return result;
    }

    public OperateResult ConnectClose()
    {
        var result = _client.ConnectClose();
        IsConnected = false;
        return result;
    }

    public OperateResult<byte[]> Read(string address, ushort length) => _client.Read(address, length);

    public Task<OperateResult<byte[]>> ReadAsync(string address, ushort length) => _client.ReadAsync(address, length);

    public OperateResult<short> ReadInt16(string address) => _client.ReadInt16(address);

    public Task<OperateResult<short>> ReadInt16Async(string address) => _client.ReadInt16Async(address);

    public OperateResult<int> ReadInt32(string address) => _client.ReadInt32(address);

    public Task<OperateResult<int>> ReadInt32Async(string address) => _client.ReadInt32Async(address);

    public OperateResult<string> ReadString(string address, ushort length = 0) => _client.ReadString(address, length);

    public Task<OperateResult<string>> ReadStringAsync(string address, ushort length = 0) => _client.ReadStringAsync(address, length);

    /// <summary>
    /// 读取Float（异步包装）
    /// </summary>
    public Task<OperateResult<float>> ReadFloatAsync(string address) => Task.FromResult(_client.ReadFloat(address));

    public OperateResult<bool[]> ReadBool(string address, ushort length) => _client.ReadBool(address, length);

    public OperateResult<bool> ReadBool(string address) => _client.ReadBool(address);

    public OperateResult Write(string address, byte[] value) => _client.Write(address, value);

    public OperateResult Write(string address, short value) => _client.Write(address, value);

    public Task<OperateResult> WriteAsync(string address, short value) => _client.WriteAsync(address, value);

    public OperateResult Write(string address, int value) => _client.Write(address, value);

    public Task<OperateResult> WriteAsync(string address, int value) => _client.WriteAsync(address, value);

    public OperateResult Write(string address, string value) => _client.Write(address, value);

    public Task<OperateResult> WriteAsync(string address, string value) => _client.WriteAsync(address, value);

    public OperateResult Write(string address, float value) => _client.Write(address, value);

    public Task<OperateResult> WriteAsync(string address, float value) => _client.WriteAsync(address, value);

    public OperateResult Write(string address, float[] value) => _client.Write(address, value);

    public Task<OperateResult> WriteAsync(string address, float[] value) => _client.WriteAsync(address, value);

    public OperateResult Write(string address, ushort[] value) => _client.Write(address, value);

    public Task<OperateResult> WriteAsync(string address, ushort[] value) => _client.WriteAsync(address, value);

    public void Dispose()
    {
        _client.ConnectClose();
        _client.Dispose();
    }

    /// <summary>
    /// 获取底层 HSL 客户端实例（用于特殊场景）
    /// </summary>
    public MelsecFxSerialOverTcp GetNativeClient() => _client;
}
