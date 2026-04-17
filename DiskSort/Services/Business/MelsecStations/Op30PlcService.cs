using INET.Tools;
using ZC.IOC;

namespace DiskSortMachine.APP.Services.Business.MelsecStations;

/// <summary>
/// 工位3 PLC服务（192.168.1.111:5551）
/// </summary>
public class Op30PlcService : MelsecStationPlcServiceBase
{
    private const string InitialForceAddress = "D6820";
    private const string FinalForceAddress = "D6822";

    public Op30PlcService([Inject(Name = "@Op30Plc")] AppLogger logger)
        : base(logger, "192.168.1.111", 5551)
    {
    }

    protected override string GetStationName() => "工位3";

    protected override async Task HandleStationSpecificStateAsync(int stateValue, CancellationToken ct)
    {
        if (stateValue != 3)
        {
            return;
        }

        var initialForce = await ReadFloatAsync(InitialForceAddress, ct);
        var finalForce = await ReadFloatAsync(FinalForceAddress, ct);

        await OnUploadRequestedAsync(initialForce, finalForce, ct);
        StationLogger.Info($"{GetStationName()} 请求上载，初拉力={initialForce:F3}, 末拉力={finalForce:F3}");
    }

    /// <summary>
    /// 预留：上载数据处理（初拉力、末拉力）
    /// </summary>
    protected virtual Task OnUploadRequestedAsync(float initialForce, float finalForce, CancellationToken ct)
    {
        return Task.CompletedTask;
    }
}
