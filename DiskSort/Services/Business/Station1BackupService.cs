using DiskSortMachine.APP.Models.Enums;
using DiskSortMachine.APP.Services.Communication;
using INET.Tools;
using ZC.IOC;

namespace DiskSortMachine.APP.Services.Business;

/// <summary>
/// 工位一备用读取服务
/// 处理S7READ22逻辑（DB1000.2触发）
/// </summary>
public class Station1BackupService : OpStationServiceBase
{
    private readonly AppLogger _logger;
    private readonly WePlcService _wePlcService;
    private readonly RfidService _rfidService;
    private readonly GearMappingService _mappingService;

    public Station1BackupService(
        [Inject(Name = "@Station1Backup")] AppLogger logger,
        WePlcService wePlcService,
        RfidService rfidService,
        GearMappingService mappingService)
        : base(logger)
    {
        _logger = logger;
        _wePlcService = wePlcService;
        _rfidService = rfidService;
        _mappingService = mappingService;
    }

    protected override async Task Main(CancellationTokenSource cts)
    {
        _logger.Info("工位一备用读取服务启动");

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

                // 处理工位一备用读取
                await ProcessStation1Backup(cts.Token);

                await Task.Delay(100, cts.Token);
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "工位一备用读取服务异常");
                await Task.Delay(1000, cts.Token);
            }
        }

        _logger.Info("工位一备用读取服务停止");
    }

    /// <summary>
    /// 处理工位一备用读取 - 对应老程序S7READ22()
    /// 触发：DB1000.2 = 1
    /// 读取：RFID1偏移22
    /// 写入：DB1000.10
    /// </summary>
    private async Task ProcessStation1Backup(CancellationToken ct)
    {
        try
        {
            // 读取DB1000.2标志位
            var flagValue = await _wePlcService.ReadInt16Async("DB1000.2", ct);
            if (flagValue != 1)
            {
                return;
            }

            _logger.Info("收到DB1000.2信号，开始处理工位一备用读取");

            // 读取RFID1数据（偏移22，读取45字节）
            var rfidBytes = await _rfidService.ReadRfid1DataAsync(0, 45);
            if (rfidBytes == null || rfidBytes.Length < 40)
            {
                _logger.Warn("工位一备用读取 RFID读取失败");
                await HandleRfidError(ct);
                return;
            }

            // 解析RFID数据（偏移22）
            var gearNumber = rfidBytes[22];
            var quantity = rfidBytes[23];
            var deviceId = System.Text.Encoding.ASCII.GetString(rfidBytes, 30, 10).Trim('\0', ' ');

            // 检查挡位号是否有效
            if (gearNumber == 0)
            {
                _logger.Warn($"工位一备用读取挡位号为0，RFID异常");
                await HandleRfidError(ct);
                return;
            }

            // 获取挡位方向
            var direction = _mappingService.GetDirection("工位一", gearNumber);
            _logger.Info($"工位一备用读取 - 设备ID: {deviceId} | 挡位号: {gearNumber} | 方向: {direction} | 数量: {quantity}");

            // 清除标志位
            await _wePlcService.WriteInt16Async("DB1000.2", 0, ct);
            _logger.Info("清除工位一备用标志位信号");

            // 根据方向写入控制信号
            short controlSignal = direction switch
            {
                FlowDirection.Straight => 1,  // 直流
                FlowDirection.Side => 2,      // 侧流
                _ => 1                         // 默认直流
            };

            await _wePlcService.WriteInt16Async("DB1000.10", controlSignal, ct);
            _logger.Info($"DB1000.10工位一备用{direction}信号发送成功");
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "处理工位一备用读取异常");
        }
    }

    /// <summary>
    /// 处理RFID错误
    /// </summary>
    private async Task HandleRfidError(CancellationToken ct)
    {
        try
        {
            // 写入RFID异常信号（直流）
            await _wePlcService.WriteInt16Async("DB1000.10", 1, ct);
            _logger.Warn($"工位一备用RFID异常，发送DB1000.10=1直流信号");

            // 清除标志位
            await _wePlcService.WriteInt16Async("DB1000.2", 0, ct);
            _logger.Info($"清除DB1000.2标志位");
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "处理工位一备用RFID错误异常");
        }
    }
}
