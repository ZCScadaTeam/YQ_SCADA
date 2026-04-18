using INET.Tools;
using DiskSortMachine.APP.Services.Business.ScrewProcess;
using DiskSortMachine.APP.Services;
using ZC.IOC;

namespace DiskSortMachine.APP.Services.Business.MelsecStations;

/// <summary>
/// 工位3 PLC服务（192.168.1.111:5551）
/// </summary>
public class Op30PlcService : OpStationServiceBase, IDisposable
{
    private const string StationName = "工位3";
    private const int ScanIntervalMs = 200;
    private const string InitialForceAddress = "D6820";
    private const string FinalForceAddress = "D6822";
    private readonly MelsecStationPlcServiceBase _plc;
    private readonly ScrewProcessCoordinator _processCoordinator;

    public Op30PlcService(
        [Inject(Name = "@Op30Plc")] AppLogger logger,
        ScrewProcessCoordinator processCoordinator)
        : base(logger)
    {
        _plc = new MelsecStationPlcServiceBase(logger, StationName, "192.168.1.111", 5551);
        _processCoordinator = processCoordinator;
    }

    protected override async Task Main(CancellationTokenSource cts)
    {
        Logger.Info($"{StationName} PLC服务启动");

        while (!cts.IsCancellationRequested)
        {
            try
            {
                if (!await _plc.EnsureConnectedAsync(cts.Token))
                {
                    continue;
                }

                await ProcessCycleAsync(cts.Token);
                await Task.Delay(ScanIntervalMs, cts.Token);
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (Exception ex)
            {
                Logger.Error(ex, $"{StationName} PLC循环异常");
                await Task.Delay(1000, cts.Token);
            }
        }

        Logger.Info($"{StationName} PLC服务停止");
    }

    private async Task ProcessCycleAsync(CancellationToken ct)
    {
        var stateValue = await _plc.ReadInt32Async(MelsecStationPlcServiceBase.StateAddress, ct);
        switch (stateValue)
        {
            case 0:
                await _plc.WriteStateAsync(1, ct);
                break;
            case 2:
                await HandleBarcodeFlowAsync(ct);
                break;
            case 3:
                var initialForce = await _plc.ReadFloatAsync(InitialForceAddress, ct);
                var finalForce = await _plc.ReadFloatAsync(FinalForceAddress, ct);
                Logger.Info($"{StationName} 请求上载，初拉力={initialForce:F3}, 末拉力={finalForce:F3}");
                _processCoordinator.OnOp30Upload(initialForce, finalForce);
                await OnUploadRequestedAsync(initialForce, finalForce, ct);
                break;
        }
    }

    private async Task HandleBarcodeFlowAsync(CancellationToken ct)
    {
        var barcode = await _plc.ReadStringSafeAsync(MelsecStationPlcServiceBase.BarcodeAddress, 40, ct);
        var partName = await _plc.ReadStringSafeAsync(MelsecStationPlcServiceBase.PartNameAddress, 20, ct);
        var partJudge = string.IsNullOrWhiteSpace(partName) ? 2 : 1;
        await _plc.WriteInt32Async(MelsecStationPlcServiceBase.PartJudgeAddress, partJudge, ct);

        var barcodeOk = !string.IsNullOrWhiteSpace(barcode);
        await _plc.WriteStateAsync(barcodeOk ? 5 : 6, ct);
        Logger.Info($"{StationName} 扫码处理完成, 条码={barcode}, 料号={partName}, 结果={(barcodeOk ? "OK" : "NG")}");
        _processCoordinator.OnAppearanceBarcodeRead(barcode, partName);
    }

    /// <summary>
    /// 预留：上载数据处理（初拉力、末拉力）
    /// </summary>
    protected virtual Task OnUploadRequestedAsync(float initialForce, float finalForce, CancellationToken ct)
    {
        return Task.CompletedTask;
    }

    public void Dispose() => _plc.Dispose();
}
