using INET.Tools;
using DiskSortMachine.APP.Services.Business.ScrewData;
using ZC.IOC;

namespace DiskSortMachine.APP.Services.Business.MelsecStations;

/// <summary>
/// 工位1 PLC服务（192.168.1.120:5551）
/// </summary>
public class Op10PlcService : MelsecStationPlcServiceBase
{
    private const string LeftScrewAddress = "D6010";
    private const string RightScrewAddress = "D6012";
    private int _leftScrewCount;
    private int _rightScrewCount;
    private readonly ScrewDataService _screwDataService;

    public Op10PlcService(
        [Inject(Name = "@Op10Plc")] AppLogger logger,
        ScrewDataService screwDataService)
        : base(logger, "192.168.1.120", 5551)
    {
        _screwDataService = screwDataService;
    }

    protected override string GetStationName() => "工位1";

    protected override async Task HandleBarcodeFlowAsync(CancellationToken ct)
    {
        // 新一轮扫码开始，清空上一轮打螺丝计数
        ResetScrewCounters();
        await base.HandleBarcodeFlowAsync(ct);
    }

    protected override async Task HandleStationSpecificStateAsync(int stateValue, CancellationToken ct)
    {
        // 3：请求上载数据（预留）
        if (stateValue == 3)
        {
            await OnUploadRequestedAsync(ct);
            return;
        }

        // 左右螺丝刀独立信号
        await HandleScrewDriverSignalAsync(LeftScrewAddress, "左", ct);
        await HandleScrewDriverSignalAsync(RightScrewAddress, "右", ct);
    }

    private async Task HandleScrewDriverSignalAsync(string address, string side, CancellationToken ct)
    {
        var signal = await ReadInt32Async(address, ct);
        if (signal != 1)
        {
            return;
        }

        await OnScrewDataRequestedAsync(side, ct);
        await WriteInt32Async(address, 10, ct); // 获取完成

        if (side == "左")
        {
            _leftScrewCount++;
        }
        else
        {
            _rightScrewCount++;
        }

        StationLogger.Info(
            $"{GetStationName()} {side}侧螺丝枪数据获取完成，{address}=10，" +
            $"本轮计数: 左={_leftScrewCount}, 右={_rightScrewCount}, 总计={_leftScrewCount + _rightScrewCount}");
    }

    private void ResetScrewCounters()
    {
        if (_leftScrewCount == 0 && _rightScrewCount == 0)
        {
            StationLogger.Info($"{GetStationName()} 扫码触发，开始新统计周期（左=0, 右=0）");
            return;
        }

        StationLogger.Info(
            $"{GetStationName()} 扫码触发，清空上一轮打螺丝计数: 左={_leftScrewCount}, 右={_rightScrewCount}, 总计={_leftScrewCount + _rightScrewCount}");
        _leftScrewCount = 0;
        _rightScrewCount = 0;
    }

    /// <summary>
    /// 预留：请求上载数据处理
    /// </summary>
    protected virtual Task OnUploadRequestedAsync(CancellationToken ct)
    {
        StationLogger.Info($"{GetStationName()} 收到请求上载数据信号（D6000=3）");
        return Task.CompletedTask;
    }

    /// <summary>
    /// 预留：获取螺丝枪数据（左右侧）
    /// </summary>
    protected virtual Task OnScrewDataRequestedAsync(string side, CancellationToken ct)
    {
        StationLogger.Info($"{GetStationName()} 收到{side}侧螺丝枪数据请求，开始读取CSV结果");

        var dto = side == "左"
            ? _screwDataService.ReadOp10LeftLastResult()
            : _screwDataService.ReadOp10RightLastResult();

        if (dto is null)
        {
            StationLogger.Warn($"{GetStationName()} {side}侧未获取到螺丝结果");
            return Task.CompletedTask;
        }

        StationLogger.Info(
            $"{GetStationName()} {side}侧螺丝结果: TorqueValue={dto.TorqueValue}, LockAngle={dto.LockAngle}, Time={dto.CurrentTime}");
        return Task.CompletedTask;
    }
}
