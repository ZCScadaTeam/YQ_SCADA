using INET.Tools;
using CurveCollect.APP.Serives;
using DiskSortMachine.APP.Config;
using DiskSortMachine.APP.Services.Business.ScrewProcess;
using DiskSortMachine.APP.Services;
using CurveCollect.APP.Views.Curves.CustomCtrl;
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
    private readonly AutoPackageAppConfig _appConfig;
    private readonly PrintService _printService;

    public Op30PlcService(
        [Inject(Name = "@Op30Plc")] AppLogger logger,
        ScrewProcessCoordinator processCoordinator,
        AutoPackageAppConfig appConfig,
        ModelSelectorViewModel modelSelector,
        PrintService printService)
        : base(logger)
    {
        _plc = new MelsecStationPlcServiceBase(logger, StationName, "192.168.1.111", 5551);
        _processCoordinator = processCoordinator;
        _appConfig = appConfig;
        _printService = printService;
        _printService.SetModelSelector(modelSelector);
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
                await HandleUploadFlowCompletedAsync(ct);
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
        if (barcodeOk)
        {
            _processCoordinator.OnAppearanceBarcodeRead(barcode, partName);
        }

        _processCoordinator.OnStationBarcodeFlowFinished(3, barcodeOk, barcode);
    }

    /// <summary>
    /// PLC D6000=3：请求上载数据，表示本工位流程结束。读取拉力、写入追溯，再写 D6000=1；存储失败也写 1，防止卡死。
    /// </summary>
    private async Task HandleUploadFlowCompletedAsync(CancellationToken ct)
    {
        Logger.Info($"{StationName} PLC D6000=3（请求上载数据），本轮流程结束，开始执行存储");
        Exception? storageException = null;
        try
        {
            var initialForce = await _plc.ReadFloatAsync(InitialForceAddress, ct);
            var finalForce = await _plc.ReadFloatAsync(FinalForceAddress, ct);
            var initialInt16 = await _plc.ReadInt16Async(InitialForceAddress, ct);
            var finalInt16 = await _plc.ReadInt16Async(FinalForceAddress, ct);
            var initialInt32 = await _plc.ReadInt32Async(InitialForceAddress, ct);
            var finalInt32 = await _plc.ReadInt32Async(FinalForceAddress, ct);
            AppGlobal.LastOp3InitialPull = initialForce;
            AppGlobal.LastOp3FinalPull = finalForce;
            Logger.Info(
                $"{StationName} 拉力原始读取对比: " +
                $"[{InitialForceAddress}] float={initialForce:F6}, int16={initialInt16}, int32={initialInt32}; " +
                $"[{FinalForceAddress}] float={finalForce:F6}, int16={finalInt16}, int32={finalInt32}");
            Logger.Info($"{StationName} 读取拉力完成（按float参与业务）：初={initialForce:F3}, 末={finalForce:F3}，写入追溯");
            _processCoordinator.OnOp30Upload(initialForce, finalForce);
            await OnUploadRequestedAsync(initialForce, finalForce, ct);
            Logger.Info($"{StationName} 存储执行完毕");
        }
        catch (Exception ex)
        {
            storageException = ex;
            Logger.Error(ex, $"{StationName} 上载阶段存储异常，仍将写 D6000=1 防止 PLC 卡死");
        }

        if (storageException == null && _appConfig.ScrewData.Op30AutoPrintAfterComplete)
        {
            try
            {
                Logger.Info($"{StationName} 流程完成且已开启自动打印，调用 PrintService.Print()");
                if (!_printService.Print())
                {
                    Logger.Warn($"{StationName} 自动打印返回 false，请检查配方与打印机");
                }
                else
                {
                    var barcode = _printService.LastPrintBarcode;
                    Logger.Info($"{StationName} 自动打印成功，绑定打印条码到总成码: {barcode}");
                    _processCoordinator.BindAssemblyBarcodeAfterPrint(barcode);
                }
            }
            catch (Exception ex)
            {
                Logger.Error(ex, $"{StationName} 自动打印异常（仍将写 D6000=1 防止 PLC 卡死）");
            }
        }

        // 打印结束后再回写 PLC 准备就绪信号（无论存储/打印是否异常，尽量写 1 防止卡死）
        try
        {
            await _plc.WriteStateAsync(1, ct);
            if (storageException != null)
            {
                Logger.Warn($"{StationName} 已向 PLC 写 D6000=1（存储异常后解锁，请检查追溯数据）");
            }
            else
            {
                Logger.Info($"{StationName} 已向 PLC 写 D6000=1（准备就绪，可进入下一产品流程）");
            }
        }
        catch (Exception ex)
        {
            Logger.Error(ex, $"{StationName} 写 D6000=1 失败，PLC 可能仍卡在 D6000=3");
            throw;
        }
    }

    /// <summary>上载扩展点（初拉力、末拉力已写入协调器后调用）。</summary>
    protected virtual Task OnUploadRequestedAsync(float initialForce, float finalForce, CancellationToken ct)
    {
        return Task.CompletedTask;
    }

    public void Dispose() => _plc.Dispose();
}
