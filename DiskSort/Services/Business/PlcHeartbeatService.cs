using DiskSortMachine.APP.Services.Communication;
using INET.Tools;
using ZC.IOC;

namespace DiskSortMachine.APP.Services.Business;

/// <summary>
/// PLC心跳服务
/// 负责管理两个PLC的心跳信号写入
/// </summary>
public class PlcHeartbeatService : OpStationServiceBase
{
    private readonly WePlcService _wePlcService;
    private readonly AutoPlcService _autoPlcService;
    private Task? _weHeartbeatTask;
    private Task? _autoHeartbeatTask;

    public PlcHeartbeatService(
        [Inject(Name = "@PlcHeartbeat")] AppLogger logger,
        WePlcService wePlcService,
        AutoPlcService autoPlcService)
        : base(logger)
    {
        _wePlcService = wePlcService;
        _autoPlcService = autoPlcService;
    }

    protected override async Task Main(CancellationTokenSource cts)
    {
        Logger.Info("PLC心跳服务启动");

        try
        {
            // 等待PLC服务连接就绪
            await WaitForPlcReady(cts.Token);

            // 启动两个PLC的心跳任务
            _weHeartbeatTask = Task.Run(async () =>
            {
                try
                {
                    await _wePlcService.StartHeartbeatAsync(cts.Token);
                }
                catch (Exception ex)
                {
                    Logger.Error(ex, "WE-包装线PLC心跳任务异常");
                }
            }, cts.Token);

            _autoHeartbeatTask = Task.Run(async () =>
            {
                try
                {
                    await _autoPlcService.StartHeartbeatAsync(cts.Token);
                }
                catch (Exception ex)
                {
                    Logger.Error(ex, "自动收包机PLC心跳任务异常");
                }
            }, cts.Token);

            Logger.Info("PLC心跳任务已启动");

            // 等待取消信号
            await Task.Delay(Timeout.Infinite, cts.Token);
        }
        catch (OperationCanceledException)
        {
            Logger.Info("PLC心跳服务收到停止信号");
        }
        catch (Exception ex)
        {
            Logger.Error(ex, "PLC心跳服务异常");
        }
        finally
        {
            // 等待心跳任务完成
            if (_weHeartbeatTask != null)
            {
                try
                {
                    await _weHeartbeatTask;
                }
                catch { }
            }

            if (_autoHeartbeatTask != null)
            {
                try
                {
                    await _autoHeartbeatTask;
                }
                catch { }
            }

            Logger.Info("PLC心跳服务停止");
        }
    }

    /// <summary>
    /// 等待PLC服务连接就绪
    /// </summary>
    private async Task WaitForPlcReady(CancellationToken ct)
    {
        Logger.Info("等待PLC服务连接就绪...");

        var maxWaitTime = TimeSpan.FromSeconds(30);
        var startTime = DateTime.Now;

        while (!ct.IsCancellationRequested)
        {
            // 检查两个PLC是否都已连接
            var weConnected = _wePlcService.IsConnected;
            var autoConnected = _autoPlcService.IsConnected;

            if (weConnected && autoConnected)
            {
                Logger.Info("两个PLC均已连接，开始心跳");
                return;
            }

            // 超时检查
            if (DateTime.Now - startTime > maxWaitTime)
            {
                Logger.Warn($"等待PLC连接超时 - WePLC: {weConnected}, AutoPLC: {autoConnected}");
                Logger.Warn("将继续启动心跳服务，但可能会有连接错误");
                return;
            }

            await Task.Delay(1000, ct);
        }
    }
}
