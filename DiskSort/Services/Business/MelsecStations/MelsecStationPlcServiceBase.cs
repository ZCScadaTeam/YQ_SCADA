using DiskSortMachine.APP.Services.Base;
using DiskSortMachine.APP.Services.Base.PlcClients;
using INET.Tools;

namespace DiskSortMachine.APP.Services.Business.MelsecStations;

/// <summary>
/// 三菱工位PLC服务基类（FX SerialOverTcp）
/// </summary>
public abstract class MelsecStationPlcServiceBase : OpStationServiceBase, IDisposable
{
    private readonly string _ipAddress;
    private readonly int _port;
    private readonly int _scanIntervalMs;
    private readonly MelsecFxSerialOverTcpPlcClient _plc;

    protected readonly AppLogger StationLogger;
    protected bool IsConnected;

    // 公共地址
    protected const string StateAddress = "D6000";
    protected const string BarcodeAddress = "D1700";
    protected const string PartNameAddress = "D1395";
    protected const string PartJudgeAddress = "D6004";

    protected MelsecStationPlcServiceBase(
        AppLogger logger,
        string ipAddress,
        int port = 5551,
        int scanIntervalMs = 200) : base(logger)
    {
        StationLogger = logger;
        _ipAddress = ipAddress;
        _port = port;
        _scanIntervalMs = scanIntervalMs;
        _plc = new MelsecFxSerialOverTcpPlcClient(_ipAddress, _port);
    }

    protected override async Task Main(CancellationTokenSource cts)
    {
        StationLogger.Info($"{GetStationName()} PLC服务启动: {_ipAddress}:{_port}");

        while (!cts.IsCancellationRequested)
        {
            try
            {
                if (!IsConnected)
                {
                    var connectResult = _plc.ConnectServer();
                    IsConnected = connectResult.IsSuccess;
                    if (!IsConnected)
                    {
                        StationLogger.Warn($"{GetStationName()} PLC连接失败: {connectResult.Message}");
                        await Task.Delay(1000, cts.Token);
                        continue;
                    }

                    StationLogger.Info($"{GetStationName()} PLC连接成功");
                }

                await ProcessCycleAsync(cts.Token);
                await Task.Delay(_scanIntervalMs, cts.Token);
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (Exception ex)
            {
                IsConnected = false;
                StationLogger.Error(ex, $"{GetStationName()} PLC循环异常");
                await Task.Delay(1000, cts.Token);
            }
        }

        _plc.ConnectClose();
        StationLogger.Info($"{GetStationName()} PLC服务停止");
    }

    private async Task ProcessCycleAsync(CancellationToken ct)
    {
        var stateResult = await _plc.ReadInt32Async(StateAddress);
        if (!stateResult.IsSuccess)
        {
            throw new InvalidOperationException($"读取状态字失败: {stateResult.Message}");
        }

        var stateValue = stateResult.Content;
        switch (stateValue)
        {
            case 0:
                await WriteStateAsync(1, ct); // 工控准备就绪
                break;
            case 2:
                await HandleBarcodeFlowAsync(ct);
                break;
            default:
                await HandleStationSpecificStateAsync(stateValue, ct);
                break;
        }
    }

    protected virtual async Task HandleBarcodeFlowAsync(CancellationToken ct)
    {
        var barcode = await ReadStringSafeAsync(BarcodeAddress, 40, ct);
        var partName = await ReadStringSafeAsync(PartNameAddress, 20, ct);

        // 预留：料号判断逻辑（当前默认读取到料号即OK）
        var partJudge = string.IsNullOrWhiteSpace(partName) ? 2 : 1;
        await WriteInt32Async(PartJudgeAddress, partJudge, ct);

        var barcodeOk = await CompareBarcodeAsync(barcode, partName, ct);
        await WriteStateAsync(barcodeOk ? 5 : 6, ct);

        StationLogger.Info($"{GetStationName()} 扫码处理完成, 条码={barcode}, 料号={partName}, 结果={(barcodeOk ? "OK" : "NG")}");
    }

    /// <summary>
    /// 预留扫码比对逻辑：当前默认条码非空即OK
    /// </summary>
    protected virtual Task<bool> CompareBarcodeAsync(string barcode, string partName, CancellationToken ct)
    {
        return Task.FromResult(!string.IsNullOrWhiteSpace(barcode));
    }

    protected abstract string GetStationName();

    protected abstract Task HandleStationSpecificStateAsync(int stateValue, CancellationToken ct);

    protected async Task<int> ReadInt32Async(string address, CancellationToken ct)
    {
        var result = await _plc.ReadInt32Async(address);
        if (!result.IsSuccess)
        {
            throw new InvalidOperationException($"读取Int32失败: {address}, {result.Message}");
        }

        return result.Content;
    }

    protected async Task<float> ReadFloatAsync(string address, CancellationToken ct)
    {
        var result = await _plc.ReadFloatAsync(address);
        if (!result.IsSuccess)
        {
            throw new InvalidOperationException($"读取Float失败: {address}, {result.Message}");
        }

        return result.Content;
    }

    protected async Task WriteInt32Async(string address, int value, CancellationToken ct)
    {
        var result = await _plc.WriteAsync(address, value);
        if (!result.IsSuccess)
        {
            throw new InvalidOperationException($"写入Int32失败: {address}={value}, {result.Message}");
        }
    }

    protected async Task WriteStateAsync(int value, CancellationToken ct)
    {
        await WriteInt32Async(StateAddress, value, ct);
    }

    protected async Task<string> ReadStringSafeAsync(string address, ushort length, CancellationToken ct)
    {
        var result = await _plc.ReadStringAsync(address, length);
        if (!result.IsSuccess)
        {
            throw new InvalidOperationException($"读取字符串失败: {address}, {result.Message}");
        }

        return (result.Content ?? string.Empty).Trim('\0', ' ', '\r', '\n', '\t');
    }

    public void Dispose()
    {
        _plc.ConnectClose();
        _plc.Dispose();
    }
}
