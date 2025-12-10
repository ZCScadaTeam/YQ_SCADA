using DiskSortMachine.APP.Models;
using DiskSortMachine.APP.Serives.MES;
using DiskSortMachine.APP.Services.Communication;
using DiskSortMachine.APP.Services.MES;
using INET.Tools;
using ZC;
using ZC.IOC;

namespace DiskSortMachine.APP.Services.Business;

/// <summary>
/// MES打印监控服务
/// 处理S7MES逻辑（DB1000.26和DB1000.28触发）
/// </summary>
public class MesPrintMonitorService : OpStationServiceBase
{
    private readonly AppLogger _logger;
    private readonly WePlcService _wePlcService;
    private readonly RfidService _rfidService;
    private readonly MesPrintService _mesPrintService;

    public MesPrintMonitorService(
        [Inject(Name = "@MESPrint")] AppLogger logger,
        WePlcService wePlcService,
        RfidService rfidService,
        MesPrintService mesPrintService)
        : base(logger)
    {
        _logger = logger;
        _wePlcService = wePlcService;
        _rfidService = rfidService;
        _mesPrintService = mesPrintService;
    }

    protected override async Task Main(CancellationTokenSource cts)
    {
        _logger.Info("MES打印监控服务启动");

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

                // 处理工位二MES打印（DB1000.26）
                await ProcessStation2Print(cts.Token);

                // 处理人工打印（DB1000.28）
                await ProcessManualPrint(cts.Token);

                await Task.Delay(100, cts.Token);
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "MES打印监控服务异常");
                await Task.Delay(1000, cts.Token);
            }
        }

        _logger.Info("MES打印监控服务停止");
    }

    /// <summary>
    /// 处理工位二MES打印 - 对应老程序S7MES()的DB1000.26部分
    /// 触发：DB1000.26 = 1
    /// 读取：RFID1偏移62
    /// 功能：调用MES打印接口
    /// </summary>
    private async Task ProcessStation2Print(CancellationToken ct)
    {
        try
        {
            // 读取DB1000.26标志位
            var flagValue = await _wePlcService.ReadInt16Async("DB1000.26", ct);
            if (flagValue != 1)
            {
                return;
            }

            _logger.Info("收到DB1000.26信号，开始处理工位二MES打印");

            // 读取RFID1数据（偏移62，读取80字节）
            var rfidBytes = await _rfidService.ReadRfid1DataAsync(0, 80);
            if (rfidBytes == null || rfidBytes.Length < 80)
            {
                _logger.Warn("工位二MES打印 RFID读取失败");
                await HandleRfidError("DB1000.26", "DB1000.34", ct);
                return;
            }

            // 解析RFID数据（偏移62）
            var gearNumber = rfidBytes[62];
            var quantity = rfidBytes[63];
            var deviceId = System.Text.Encoding.ASCII.GetString(rfidBytes, 70, 10).Trim('\0', ' ');

            // 检查挡位号是否有效
            if (gearNumber == 0)
            {
                _logger.Warn($"工位二MES打印挡位号为0，RFID异常");
                await HandleRfidError("DB1000.26", "DB1000.34", ct);
                return;
            }

            _logger.Info($"工位二MES打印 - 设备ID: {deviceId} | 挡位号: {gearNumber} | 数量: {quantity}");

            // 调用MES打印接口
            var packageInfo = new PackageInfo
            {
                BinNumber = gearNumber,
                Barcode = deviceId,
                Quantity = quantity,
                PipelineName = "11",
                SideCode = "A",
                Timestamp = DateTime.Now
            };

            var result = await _mesPrintService.SendPrintRequestAsync(packageInfo, ct);

            if (result.IsOk())
            {
                _logger.Info("工位二MES打印请求成功");
                // 可选：写入DB1000.12通知PLC打印侧标签
                await _wePlcService.WriteInt16Async("DB1000.12", 1, ct);
                _logger.Info("告知MES打印侧标签 DB1000.12=1");
            }
            else
            {
                _logger.Error($"工位二MES打印请求失败: {result.Message} 异常信息:{result.Exception}");
            }

            // 清除标志位
            await _wePlcService.WriteInt16Async("DB1000.26", 0, ct);
            _logger.Info("清除工位二MES打印标志位");
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "处理工位二MES打印异常");
        }
    }

    /// <summary>
    /// 处理人工打印 - 对应老程序S7MES()的DB1000.28部分
    /// 触发：DB1000.28 = 1
    /// 读取：RFID1偏移122
    /// 功能：调用MES打印接口
    /// </summary>
    private async Task ProcessManualPrint(CancellationToken ct)
    {
        try
        {
            // 读取DB1000.28标志位
            var flagValue = await _wePlcService.ReadInt16Async("DB1000.28", ct);
            if (flagValue != 1)
            {
                return;
            }

            _logger.Info("收到DB1000.28信号，开始处理人工打印");

            // 读取RFID1数据（偏移122，读取足够字节）
            var rfidBytes = await _rfidService.ReadRfid1DataAsync(0, 145);
            if (rfidBytes == null || rfidBytes.Length < 140)
            {
                _logger.Warn("人工打印 RFID读取失败");
                await HandleRfidError("DB1000.28", "DB1000.36", ct);
                return;
            }

            // 解析RFID数据（偏移122）
            var gearNumber = rfidBytes[122];
            var quantity = rfidBytes[123];
            var deviceId = System.Text.Encoding.ASCII.GetString(rfidBytes, 130, 10).Trim('\0', ' ');

            // 检查挡位号是否有效
            if (gearNumber == 0)
            {
                _logger.Warn($"人工打印挡位号为0，RFID异常");
                await HandleRfidError("DB1000.28", "DB1000.36", ct);
                return;
            }

            _logger.Info($"人工打印 - 设备ID: {deviceId} | 挡位号: {gearNumber} | 数量: {quantity}");

            // 调用MES打印接口
            var packageInfo = new PackageInfo
            {
                BinNumber = gearNumber,
                Barcode = deviceId,
                Quantity = quantity,
                PipelineName = "11",
                SideCode = "A",
                Timestamp = DateTime.Now
            };

            var result = await _mesPrintService.SendPrintRequestAsync(packageInfo, ct);

            if (result.IsOk())
            {
                _logger.Info("人工打印请求成功");
            }
            else
            {
                _logger.Error($"人工打印请求失败: {result.Message}");
            }

            // 清除标志位
            await _wePlcService.WriteInt16Async("DB1000.28", 0, ct);
            _logger.Info("清除人工打印标志位");
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "处理人工打印异常");
        }
    }

    /// <summary>
    /// 处理RFID错误
    /// </summary>
    private async Task HandleRfidError(string flagAddress, string errorAddress, CancellationToken ct)
    {
        try
        {
            // 写入RFID异常信号
            await _wePlcService.WriteInt16Async(errorAddress, 1, ct);
            _logger.Warn($"RFID异常，发送{errorAddress}=1信号");

            // 清除标志位
            await _wePlcService.WriteInt16Async(flagAddress, 0, ct);
            _logger.Info($"清除{flagAddress}标志位");
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "处理RFID错误异常");
        }
    }
}
