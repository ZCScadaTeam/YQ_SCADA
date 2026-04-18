using INET.Tools;
using DiskSortMachine.APP.Services.Communication;
using DiskSortMachine.APP.Services.Business.ScrewData;
using DiskSortMachine.APP.Services.Business.ScrewProcess;
using DiskSortMachine.APP.Services;
using ZC.IOC;

namespace DiskSortMachine.APP.Services.Business.MelsecStations;

/// <summary>
/// 工位1 PLC服务（192.168.1.120:5551）
/// </summary>
public class Op10PlcService : OpStationServiceBase, IDisposable
{
    private const string StationName = "工位1";
    private const string LeftScrewAddress = "D6010";
    private const string RightScrewAddress = "D6012";
    private const int ScanIntervalMs = 200;
    private int _leftScrewCount;
    private int _rightScrewCount;
    private readonly ScrewDataService _screwDataService;
    private readonly ScrewProcessCoordinator _processCoordinator;
    private readonly ScrewGunTcpService _screwGunTcpService;
    private readonly MelsecStationPlcServiceBase _plc;

    public Op10PlcService(
        [Inject(Name = "@Op10Plc")] AppLogger logger,
        ScrewDataService screwDataService,
        ScrewProcessCoordinator processCoordinator,
        ScrewGunTcpService screwGunTcpService)
        : base(logger)
    {
        _screwDataService = screwDataService;
        _processCoordinator = processCoordinator;
        _screwGunTcpService = screwGunTcpService;
        _plc = new MelsecStationPlcServiceBase(logger, StationName, "192.168.1.120", 5551);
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
            default:
                await HandleScrewDriverSignalAsync(LeftScrewAddress, "左", ct);
                await HandleScrewDriverSignalAsync(RightScrewAddress, "右", ct);
                break;
        }
    }

    private async Task HandleBarcodeFlowAsync(CancellationToken ct)
    {
        ResetScrewCounters();

        var barcode = await _plc.ReadStringSafeAsync(MelsecStationPlcServiceBase.BarcodeAddress, 40, ct);
        var partName = await _plc.ReadStringSafeAsync(MelsecStationPlcServiceBase.PartNameAddress, 20, ct);
        var partJudge = string.IsNullOrWhiteSpace(partName) ? 2 : 1;
        await _plc.WriteInt32Async(MelsecStationPlcServiceBase.PartJudgeAddress, partJudge, ct);

        var barcodeOk = !string.IsNullOrWhiteSpace(barcode);
        var sendOk = false;
        if (barcodeOk)
        {
            sendOk = await _screwGunTcpService.SendBarcodeToOp10Async(barcode!, ct);
            Logger.Info(
                $"{StationName} 扫码后下发螺丝枪条码结果={(sendOk ? "成功" : "失败")}, 条码={barcode}");
            if (sendOk)
            {
                _processCoordinator.OnAppearanceBarcodeRead(barcode, partName);
            }
        }

        var finalOk = barcodeOk && sendOk;
        await _plc.WriteStateAsync(finalOk ? 5 : 6, ct);
        Logger.Info($"{StationName} 扫码处理完成, 条码={barcode}, 料号={partName}, 结果={(finalOk ? "OK" : "NG")}");
        _processCoordinator.OnStationBarcodeFlowFinished(1, finalOk, barcode);
    }

    private async Task HandleScrewDriverSignalAsync(string address, string side, CancellationToken ct)
    {
        var signal = await _plc.ReadInt32Async(address, ct);
        if (signal == 1)
        {
            await OnScrewDataRequestedAsync(side, ct);
            await _plc.WriteInt32Async(address, 10, ct);

            if (side == "左")
            {
                _leftScrewCount++;
            }
            else
            {
                _rightScrewCount++;
            }

            Logger.Info(
                $"{StationName} {side}侧螺丝枪数据获取完成，{address}=10，" +
                $"本轮计数: 左={_leftScrewCount}, 右={_rightScrewCount}, 总计={_leftScrewCount + _rightScrewCount}");
        }
    }

    private void ResetScrewCounters()
    {
        if (_leftScrewCount == 0 && _rightScrewCount == 0)
        {
            Logger.Info($"{StationName} 扫码触发，开始新统计周期（左=0, 右=0）");
            return;
        }

        Logger.Info(
            $"{StationName} 扫码触发，清空上一轮打螺丝计数: 左={_leftScrewCount}, 右={_rightScrewCount}, 总计={_leftScrewCount + _rightScrewCount}");
        _leftScrewCount = 0;
        _rightScrewCount = 0;
    }

    /// <summary>
    /// PLC D6000=3：请求上载数据，表示本工位流程结束。先存储与复位，再写 D6000=1；存储失败也写 1，防止卡死。
    /// </summary>
    private async Task HandleUploadFlowCompletedAsync(CancellationToken ct)
    {
        Logger.Info($"{StationName} PLC D6000=3（请求上载数据），本轮流程结束，开始执行存储与复位");
        Exception? storageException = null;
        try
        {
            await OnUploadRequestedAsync(ct);
            if (_leftScrewCount != 0 || _rightScrewCount != 0)
            {
                Logger.Info(
                    $"{StationName} 上载完成，复位打螺丝计数（清左={_leftScrewCount}, 右={_rightScrewCount}）");
            }

            _leftScrewCount = 0;
            _rightScrewCount = 0;
            Logger.Info($"{StationName} 存储与复位执行完毕（计数已供下一产品使用）");
        }
        catch (Exception ex)
        {
            storageException = ex;
            Logger.Error(ex, $"{StationName} 上载阶段存储/复位异常，仍将写 D6000=1 防止 PLC 卡死");
        }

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

    /// <summary>请求上载时的存储逻辑（追溯「工位1完成」等），由 <see cref="HandleUploadFlowCompletedAsync"/> 调用。</summary>
    protected virtual Task OnUploadRequestedAsync(CancellationToken ct)
    {
        _processCoordinator.MarkOp1StationCompleted();
        return Task.CompletedTask;
    }

    /// <summary>
    /// 预留：获取螺丝枪数据（左右侧）
    /// </summary>
    protected virtual Task OnScrewDataRequestedAsync(string side, CancellationToken ct)
    {
        Logger.Info($"{StationName} 收到{side}侧螺丝枪数据请求，开始读取CSV结果");

        var dto = side == "左"
            ? _screwDataService.ReadOp10LeftLastResult()
            : _screwDataService.ReadOp10RightLastResult();

        if (dto is null)
        {
            Logger.Warn($"{StationName} {side}侧未获取到螺丝结果，以扭矩/角度0写入追溯并参与保存");
            dto = ScrewDataDto.MissingGunReading;
        }

        _processCoordinator.OnOp1ScrewData(side, dto);
        Logger.Info(
            $"{StationName} {side}侧螺丝结果: TorqueValue={dto.TorqueValue}, LockAngle={dto.LockAngle}, Time={dto.CurrentTime}");
        return Task.CompletedTask;
    }

    public void Dispose() => _plc.Dispose();
}
