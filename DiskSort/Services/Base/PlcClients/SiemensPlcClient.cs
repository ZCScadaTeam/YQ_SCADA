using DiskSortMachine.APP.Services.Base;
using HslCommunication;
using HslCommunication.Core;
using HslCommunication.Profinet.Siemens;

namespace DiskSortMachine.APP.Services.Base.PlcClients;

/// <summary>
/// 西门子PLC客户端适配器
/// </summary>
public class SiemensPlcClient : IPlcClient
{
    private readonly SiemensS7Net _client;
    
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
    
    public SiemensPlcClient(SiemensPLCS plcType, string ipAddress, int port = 102)
    {
        _client = new SiemensS7Net(plcType, ipAddress);
        _client.Port = port;
    }
    
    public OperateResult ConnectServer() => _client.ConnectServer();
    
    public OperateResult ConnectClose() => _client.ConnectClose();
    
    public OperateResult<byte[]> Read(string address, ushort length) => _client.Read(address, length);
    
    public Task<OperateResult<byte[]>> ReadAsync(string address, ushort length) => _client.ReadAsync(address, length);
    
    public OperateResult<short> ReadInt16(string address) => _client.ReadInt16(address);
    
    public Task<OperateResult<short>> ReadInt16Async(string address) => _client.ReadInt16Async(address);
    
    public OperateResult<int> ReadInt32(string address) => _client.ReadInt32(address);
    
    public Task<OperateResult<int>> ReadInt32Async(string address) => _client.ReadInt32Async(address);
    
    public OperateResult<string> ReadString(string address, ushort length = 0) => _client.ReadString(address, length);
    
    public Task<OperateResult<string>> ReadStringAsync(string address, ushort length = 0) => _client.ReadStringAsync(address, length);
    
    public OperateResult<bool[]> ReadBool(string address, ushort length) => _client.ReadBool(address, length);
    public OperateResult<bool> ReadBool(string address)
    {
       return _client.ReadBool(address);
    }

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
        _client?.ConnectClose();
        _client?.Dispose();
    }
}
