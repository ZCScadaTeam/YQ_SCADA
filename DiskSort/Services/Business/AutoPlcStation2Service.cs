using DiskSortMachine.APP.Services.Communication;
using INET.Tools;
using ZC.IOC;

namespace DiskSortMachine.APP.Services.Business;

/// <summary>
/// 自动收包机PLC工位2服务
/// 对应老程序的Readplc2()方法
/// </summary>
public class AutoPlcStation2Service : OpStationServiceBase
{
    private readonly AppLogger _logger;
    private readonly AutoPlcService _autoPlcService;
    private readonly RfidService _rfidService;

    public AutoPlcStation2Service(
        [Inject(Name = "@AutoPlcStation2")] AppLogger logger,
        AutoPlcService autoPlcService,
        RfidService rfidService)
        : base(logger)
    {
        _logger = logger;
        _autoPlcService = autoPlcService;
        _rfidService = rfidService;
    }

    protected override async Task Main(CancellationTokenSource cts)
    {
        _logger.Info("自动收包机PLC工位2服务启动");

        while (!cts.IsCancellationRequested)
        {
            try
            {
                // 等待PLC服务就绪
                if (!_autoPlcService.IsConnected)
                {
                    await Task.Delay(1000, cts.Token);
                    continue;
                }

                // 处理工位2读取
                await ProcessStation2(cts.Token);

                await Task.Delay(500, cts.Token);
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "自动收包机PLC工位2服务异常");
                await Task.Delay(1000, cts.Token);
            }
        }

        _logger.Info("自动收包机PLC工位2服务停止");
    }

    /// <summary>
    /// 处理工位2读取 - 对应老程序Readplc2()
    /// 触发：DB1001.4 = 1
    /// 读取：RFID2偏移152
    /// 写入：DB1001.272（数据字符串）
    /// 响应：DB1001.12 = 1（成功）或 2（失败）
    /// </summary>
    private async Task ProcessStation2(CancellationToken ct)
    {
        try
        {
            // 读取DB1001.4标志位
            var flagValue = await _autoPlcService.ReadInt32Async("DB1001.4", ct);
            if (flagValue != 1)
            {
                return;
            }

            _logger.Info("收到工位2的信号 DB1001.4=1");

            // 读取RFID2数据（偏移152，读取足够字节）
            var rfidBytes = await _rfidService.ReadRfid2DataAsync(0, 182);
            if (rfidBytes == null || rfidBytes.Length < 172)
            {
                _logger.Warn("工位2 RFID2读取失败");
                await HandleRfidError(ct);
                return;
            }

            // 解析RFID数据（偏移152）
            var gearNumber = rfidBytes[152];
            var quantity = rfidBytes[153];
            var deviceId = System.Text.Encoding.ASCII.GetString(rfidBytes, 160, 10).Trim('\0', ' ');
            var line = System.Text.Encoding.ASCII.GetString(rfidBytes, 170, 1).Trim('\0', ' ');
            var side = System.Text.Encoding.ASCII.GetString(rfidBytes, 171, 1).Trim('\0', ' ');

            // 检查挡位号是否有效
            if (gearNumber == 0)
            {
                _logger.Warn($"工位2挡位号为0，RFID异常");
                await HandleRfidError(ct);
                return;
            }

            _logger.Info($"工位2 - 挡位号: {gearNumber} | 设备ID: {deviceId} | 数量: {quantity} | 线别: {line} | 侧边: {side}");

            // 清除标志位
            await _autoPlcService.WriteInt32Async("DB1001.4", 0, ct);
            _logger.Info("RFID2数据清除成功");

            // 构造数据字符串并写入DB1001.272
            var dataString = $"{gearNumber},{quantity},{deviceId},{line},{side}";
            await _autoPlcService.WriteStringAsync("DB1001.272", dataString, ct);
            _logger.Info($"数据发送成功！挡位号：{gearNumber} UID：{deviceId} 数量：{quantity} 线别:{line} 侧边：{side}");

            // 写入成功响应
            await _autoPlcService.WriteInt32Async("DB1001.12", 1, ct);
            _logger.Info("RFID2读取成功");
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "处理工位2异常");
        }
    }

    /// <summary>
    /// 处理RFID错误
    /// </summary>
    private async Task HandleRfidError(CancellationToken ct)
    {
        try
        {
            // 写入RFID异常信号
            await _autoPlcService.WriteInt32Async("DB1001.12", 2, ct);
            _logger.Warn($"RFID2读取失败，发送DB1001.12=2");

            // 清除标志位
            await _autoPlcService.WriteInt32Async("DB1001.4", 0, ct);
            _logger.Info($"返回码2清除成功");
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "处理RFID错误异常");
        }
    }
}
