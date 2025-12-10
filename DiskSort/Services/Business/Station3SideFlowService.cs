using DiskSortMachine.APP.Services.Communication;
using INET.Tools;
using ZC.IOC;

namespace DiskSortMachine.APP.Services.Business;

/// <summary>
/// 工位三侧边判断服务
/// 处理AB1和AB2逻辑（DB1000.72和DB1000.76）
/// </summary>
public class Station3SideFlowService : OpStationServiceBase
{
    private readonly AppLogger _logger;
    private readonly WePlcService _wePlcService;
    private readonly RfidService _rfidService;

    public Station3SideFlowService(
        [Inject(Name = "@Station3Side")] AppLogger logger,
        WePlcService wePlcService,
        RfidService rfidService)
        : base(logger)
    {
        _logger = logger;
        _wePlcService = wePlcService;
        _rfidService = rfidService;
    }

    protected override async Task Main(CancellationTokenSource cts)
    {
        _logger.Info("工位三侧边判断服务启动");

        while (!cts.IsCancellationRequested)
        {
            try
            {
                // 等待PLC服务就绪
                if (!_wePlcService.IsConnected)
                {
                    await Task.Delay(1000, cts.Token);
                    continue;
                }

                // 处理AB1 - DB1000.72触发
                await ProcessSideFlow1(cts.Token);

                // 处理AB2 - DB1000.76触发
                await ProcessSideFlow2(cts.Token);

                await Task.Delay(100, cts.Token);
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "工位三侧边判断服务异常");
                await Task.Delay(1000, cts.Token);
            }
        }

        _logger.Info("工位三侧边判断服务停止");
    }

    /// <summary>
    /// 处理侧边判断1 - 对应老程序AB1()
    /// 触发：DB1000.72 = 1
    /// 读取：RFID2偏移111
    /// 写入：DB1000.80
    /// </summary>
    private async Task ProcessSideFlow1(CancellationToken ct)
    {
        try
        {
            // 读取DB1000.72标志位
            var flagValue = await _wePlcService.ReadInt16Async("DB1000.72", ct);
            if (flagValue != 1)
            {
                return;
            }

            _logger.Info("收到DB1000.72信号，开始处理侧边判断1");

            // 清除标志位
            await _wePlcService.WriteInt16Async("DB1000.72", 0, ct);
            _logger.Info("DB1000.72标志位清除成功");

            // 读取RFID2数据，偏移111（侧边信息）
            var rfidBytes = await _rfidService.ReadRfid2DataAsync(0, 120);
            if (rfidBytes == null || rfidBytes.Length < 112)
            {
                _logger.Warn("侧边判断1 RFID2读取失败");
                return;
            }

            // 解析侧边信息（偏移111，1字节）
            var sideCode = System.Text.Encoding.ASCII.GetString(rfidBytes, 111, 1);
            _logger.Info($"侧边判断1 - 侧边代码: {sideCode}");

            // 根据侧边写入控制信号
            short controlSignal;
            if (sideCode == "A")
            {
                controlSignal = 1;
                await _wePlcService.WriteInt16Async("DB1000.80", controlSignal, ct);
                _logger.Info($"侧边判断1 - 侧边A，发送DB1000.80={controlSignal}");
            }
            else if (sideCode == "B")
            {
                controlSignal = 2;
                await _wePlcService.WriteInt16Async("DB1000.80", controlSignal, ct);
                _logger.Info($"侧边判断1 - 侧边B，发送DB1000.80={controlSignal}");
            }
            else
            {
                _logger.Warn($"侧边判断1 - 未知侧边代码: {sideCode}");
            }
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "处理侧边判断1异常");
        }
    }

    /// <summary>
    /// 处理侧边判断2 - 对应老程序AB2()
    /// 触发：DB1000.76 = 1
    /// 读取：RFID2偏移141
    /// 写入：DB1000.82
    /// </summary>
    private async Task ProcessSideFlow2(CancellationToken ct)
    {
        try
        {
            // 读取DB1000.76标志位
            var flagValue = await _wePlcService.ReadInt16Async("DB1000.76", ct);
            if (flagValue != 1)
            {
                return;
            }

            _logger.Info("收到DB1000.76信号，开始处理侧边判断2");

            // 清除标志位
            await _wePlcService.WriteInt16Async("DB1000.76", 0, ct);
            _logger.Info("DB1000.76标志位清除成功");

            // 读取RFID2数据，偏移141（侧边信息）
            var rfidBytes = await _rfidService.ReadRfid2DataAsync(0, 150);
            if (rfidBytes == null || rfidBytes.Length < 142)
            {
                _logger.Warn("侧边判断2 RFID2读取失败");
                return;
            }

            // 解析侧边信息（偏移141，1字节）
            var sideCode = System.Text.Encoding.ASCII.GetString(rfidBytes, 141, 1);
            _logger.Info($"侧边判断2 - 侧边代码: {sideCode}");

            // 根据侧边写入控制信号
            short controlSignal;
            if (sideCode == "A")
            {
                controlSignal = 1;
                await _wePlcService.WriteInt16Async("DB1000.82", controlSignal, ct);
                _logger.Info($"侧边判断2 - 侧边A，发送DB1000.82={controlSignal}");
            }
            else if (sideCode == "B")
            {
                controlSignal = 2;
                await _wePlcService.WriteInt16Async("DB1000.82", controlSignal, ct);
                _logger.Info($"侧边判断2 - 侧边B，发送DB1000.82={controlSignal}");
            }
            else
            {
                _logger.Warn($"侧边判断2 - 未知侧边代码: {sideCode}");
            }
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "处理侧边判断2异常");
        }
    }
}
