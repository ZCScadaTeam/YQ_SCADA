using DiskSortMachine.APP.Services.Base.PlcClients;
using INET.Tools;

namespace DiskSortMachine.APP.Services.Business.MelsecStations;

/// <summary>
/// 三菱工位PLC通信助手（组合方式，便于各工位独立调试）
/// </summary>
public sealed class MelsecStationPlcServiceBase : IDisposable
{
    private readonly MelsecFxSerialOverTcpPlcClient _plc;
    private readonly AppLogger _logger;
    private readonly string _stationName;
    private readonly string _ipAddress;
    private readonly int _port;
    private bool _isConnected;

    // 公共地址
    public const string StateAddress = "D6000";
    public const string BarcodeAddress = "D450";
    public const string PartNameAddress = "D1395";
    public const string PartJudgeAddress = "D6004";

    public MelsecStationPlcServiceBase(
        AppLogger logger,
        string stationName,
        string ipAddress,
        int port = 5551)
    {
        _logger = logger;
        _stationName = stationName;
        _ipAddress = ipAddress;
        _port = port;
        _plc = new MelsecFxSerialOverTcpPlcClient(_ipAddress, _port);
    }

    public async Task<bool> EnsureConnectedAsync(CancellationToken ct)
    {
        if (_isConnected)
        {
            return true;
        }

        var connectResult = _plc.ConnectServer();
        _isConnected = connectResult.IsSuccess;
        if (!_isConnected)
        {
            _logger.Warn($"{_stationName} PLC连接失败: {connectResult.Message}");
            await Task.Delay(1000, ct);
            return false;
        }

        _logger.Info($"{_stationName} PLC连接成功: {_ipAddress}:{_port}");
        return true;
    }

    public async Task<int> ReadInt32Async(string address, CancellationToken ct)
    {
        var result = await _plc.ReadInt32Async(address);
        if (!result.IsSuccess)
        {
            throw new InvalidOperationException($"读取Int32失败: {address}, {result.Message}");
        }

        return result.Content;
    }

    public async Task<short> ReadInt16Async(string address, CancellationToken ct)
    {
        var result = await _plc.ReadInt16Async(address);
        if (!result.IsSuccess)
        {
            throw new InvalidOperationException($"读取Int16失败: {address}, {result.Message}");
        }

        return result.Content;
    }

    public async Task<float> ReadFloatAsync(string address, CancellationToken ct)
    {
        var result = await _plc.ReadFloatAsync(address);
        if (!result.IsSuccess)
        {
            throw new InvalidOperationException($"读取Float失败: {address}, {result.Message}");
        }

        return result.Content;
    }

    public async Task WriteInt32Async(string address, int value, CancellationToken ct)
    {
        var result = await _plc.WriteAsync(address, value);
        if (!result.IsSuccess)
        {
            throw new InvalidOperationException($"写入Int32失败: {address}={value}, {result.Message}");
        }
    }

    public Task WriteStateAsync(int value, CancellationToken ct)
    {
        return WriteInt32Async(StateAddress, value, ct);
    }

    public async Task<string> ReadStringSafeAsync(string address, ushort length, CancellationToken ct)
    {
        var b = _plc._client.ByteTransform.IsStringReverseByteWord;
        _plc._client.ByteTransform.IsStringReverseByteWord = true;
         b = _plc._client.ByteTransform.IsStringReverseByteWord;
        var result = await _plc.ReadStringAsync(address, length);
        _plc._client.ByteTransform.IsStringReverseByteWord = false;
        b = _plc._client.ByteTransform.IsStringReverseByteWord;
         result = await _plc.ReadStringAsync(address, length);
        if (!result.IsSuccess)
        {
            throw new InvalidOperationException($"读取字符串失败: {address}, {result.Message}");
        }

        return (result.Content ?? string.Empty).Trim('\0', ' ', '\r', '\n', '\t');
    }

    public void Dispose()
    {
        _isConnected = false;
        _plc.ConnectClose();
        _plc.Dispose();
    }
}
