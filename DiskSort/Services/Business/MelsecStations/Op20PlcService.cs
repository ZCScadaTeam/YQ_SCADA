using INET.Tools;
using DiskSortMachine.APP.Services.Business.ScrewData;
using DiskSortMachine.APP.Services.Business.ScrewProcess;
using DiskSortMachine.APP.Services;
using ZC.IOC;

namespace DiskSortMachine.APP.Services.Business.MelsecStations;

/// <summary>
/// 工位2 PLC服务（192.168.1.130:5551）
/// </summary>
public class Op20PlcService : OpStationServiceBase, IDisposable
{
    private const string StationName = "工位2";
    private const int ScanIntervalMs = 200;
    private int _screwCount;
    private readonly ScrewDataService _screwDataService;
    private readonly ScrewProcessCoordinator _processCoordinator;
    private readonly MelsecStationPlcServiceBase _plc;

    public Op20PlcService(
        [Inject(Name = "@Op20Plc")] AppLogger logger,
        ScrewDataService screwDataService,
        ScrewProcessCoordinator processCoordinator)
        : base(logger)
    {
        _screwDataService = screwDataService;
        _processCoordinator = processCoordinator;
        _plc = new MelsecStationPlcServiceBase(logger, StationName, "192.168.1.130", 5551);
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
                await OnUploadRequestedAsync(ct);
                break;
            case 10:
                await OnScrewDataRequestedAsync(ct);
                await _plc.WriteStateAsync(20, ct);
                _screwCount++;
                Logger.Info($"{StationName} 螺丝刀数据获取完成，D6000=20，本轮计数={_screwCount}");
                break;
        }
    }

    private async Task HandleBarcodeFlowAsync(CancellationToken ct)
    {
        ResetScrewCounter();

        var barcode = await _plc.ReadStringSafeAsync(MelsecStationPlcServiceBase.BarcodeAddress, 40, ct);
        var partName = await _plc.ReadStringSafeAsync(MelsecStationPlcServiceBase.PartNameAddress, 20, ct);
        var partJudge = string.IsNullOrWhiteSpace(partName) ? 2 : 1;
        await _plc.WriteInt32Async(MelsecStationPlcServiceBase.PartJudgeAddress, partJudge, ct);

        var barcodeOk = !string.IsNullOrWhiteSpace(barcode);
        await _plc.WriteStateAsync(barcodeOk ? 5 : 6, ct);
        Logger.Info($"{StationName} 扫码处理完成, 条码={barcode}, 料号={partName}, 结果={(barcodeOk ? "OK" : "NG")}");
        _processCoordinator.OnAppearanceBarcodeRead(barcode, partName);
    }

    private void ResetScrewCounter()
    {
        if (_screwCount == 0)
        {
            Logger.Info($"{StationName} 扫码触发，开始新统计周期（计数=0）");
            return;
        }

        Logger.Info($"{StationName} 扫码触发，清空上一轮打螺丝计数: {_screwCount}");
        _screwCount = 0;
    }

    /// <summary>请求上载（D6000=3）：视为本工位流程完成，写入追溯表「工位2完成」</summary>
    protected virtual Task OnUploadRequestedAsync(CancellationToken ct)
    {
        Logger.Info($"{StationName} 收到请求上载数据信号（D6000=3）");
        _processCoordinator.MarkOp2StationCompleted();
        return Task.CompletedTask;
    }

    /// <summary>
    /// 预留：螺丝刀数据获取
    /// </summary>
    protected virtual Task OnScrewDataRequestedAsync(CancellationToken ct)
    {
        Logger.Info($"{StationName} 收到螺丝刀数据请求（D6000=10），开始读取CSV结果");

        var dto = _screwDataService.ReadOp20LastResult();
        if (dto is null)
        {
            Logger.Warn($"{StationName} 未获取到螺丝结果");
            return Task.CompletedTask;
        }

        _processCoordinator.OnOp2ScrewData(dto);
        Logger.Info(
            $"{StationName} 螺丝结果: TorqueValue={dto.TorqueValue}, LockAngle={dto.LockAngle}, Time={dto.CurrentTime}");
        return Task.CompletedTask;
    }

    public void Dispose() => _plc.Dispose();
}
