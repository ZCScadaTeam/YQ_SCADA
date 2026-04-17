using INET.Tools;
using DiskSortMachine.APP.Services.Business.ScrewData;
using ZC.IOC;

namespace DiskSortMachine.APP.Services.Business.MelsecStations;

/// <summary>
/// 工位2 PLC服务（192.168.1.130:5551）
/// </summary>
public class Op20PlcService : MelsecStationPlcServiceBase
{
    private int _screwCount;
    private readonly ScrewDataService _screwDataService;

    public Op20PlcService(
        [Inject(Name = "@Op20Plc")] AppLogger logger,
        ScrewDataService screwDataService)
        : base(logger, "192.168.1.130", 5551)
    {
        _screwDataService = screwDataService;
    }

    protected override string GetStationName() => "工位2";

    protected override async Task HandleBarcodeFlowAsync(CancellationToken ct)
    {
        // 新一轮扫码开始，清空上一轮打螺丝计数
        ResetScrewCounter();
        await base.HandleBarcodeFlowAsync(ct);
    }

    protected override async Task HandleStationSpecificStateAsync(int stateValue, CancellationToken ct)
    {
        switch (stateValue)
        {
            case 3:
                await OnUploadRequestedAsync(ct); // 预留
                break;
            case 10:
                await OnScrewDataRequestedAsync(ct);
                await WriteStateAsync(20, ct); // 螺丝刀数据获取完成
                _screwCount++;
                StationLogger.Info($"{GetStationName()} 螺丝刀数据获取完成，D6000=20，本轮计数={_screwCount}");
                break;
        }
    }

    private void ResetScrewCounter()
    {
        if (_screwCount == 0)
        {
            StationLogger.Info($"{GetStationName()} 扫码触发，开始新统计周期（计数=0）");
            return;
        }

        StationLogger.Info($"{GetStationName()} 扫码触发，清空上一轮打螺丝计数: {_screwCount}");
        _screwCount = 0;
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
    /// 预留：螺丝刀数据获取
    /// </summary>
    protected virtual Task OnScrewDataRequestedAsync(CancellationToken ct)
    {
        StationLogger.Info($"{GetStationName()} 收到螺丝刀数据请求（D6000=10），开始读取CSV结果");

        var dto = _screwDataService.ReadOp20LastResult();
        if (dto is null)
        {
            StationLogger.Warn($"{GetStationName()} 未获取到螺丝结果");
            return Task.CompletedTask;
        }

        StationLogger.Info(
            $"{GetStationName()} 螺丝结果: TorqueValue={dto.TorqueValue}, LockAngle={dto.LockAngle}, Time={dto.CurrentTime}");
        return Task.CompletedTask;
    }
}
