using DiskSortMachine.APP.Config;
using DiskSortMachine.APP.Models;
using DiskSortMachine.APP.Models.Enums;
using INET.Tools;
using System.Text;
using DiskSortMachine.APP.Services;
using DiskSortMachine.APP.Services.Business;
using DiskSortMachine.APP.Services.Communication;
using ZC;
using ZC.IOC;
using ZC.TaskService;

namespace DiskSortMachine.APP.Services.Business;

/// <summary>
/// 分流控制服务
/// 处理工位一和工位二的分流逻辑
/// </summary>
public class FlowControlService : OpStationServiceBase
{
    private readonly AppLogger _logger;
    private readonly WePlcService _wePlcService;
    private readonly RfidService _rfidService;
    private readonly GearMappingService _mappingService;
    private readonly AutoPackageAppConfig _config;

    // 事件：分流完成
    public event EventHandler<FlowCompletedEventArgs>? FlowCompleted;

    public FlowControlService(
        [Inject(Name = "@FlowControl")] AppLogger logger,
        WePlcService wePlcService,
        RfidService rfidService,
        GearMappingService mappingService,
        AutoPackageAppConfig config)
        : base(logger)
    {
        _logger = logger;
        _wePlcService = wePlcService;
        _rfidService = rfidService;
        _mappingService = mappingService;
        _config = config;
    }

    protected override async Task Main(CancellationTokenSource cts)
    {
        _logger.Info("分流控制服务启动");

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

                // 处理工位一
                await ProcessStation1(cts.Token);

                // 处理工位二
                await ProcessStation2(cts.Token);

                await Task.Delay(100, cts.Token);
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "分流控制服务异常");
                await Task.Delay(1000, cts.Token);
            }
        }

        _logger.Info("分流控制服务停止");
    }

    /// <summary>
    /// 处理工位一的分流逻辑
    /// 对应原代码的 S7READ() 方法
    /// </summary>
    private async Task ProcessStation1(CancellationToken ct)
    {
        try
        {
            // 读取DB1000.0标志位
            var flagValue = await _wePlcService.ReadInt16Async("DB1000.0", ct);
            if (flagValue != 1)
            {
                return;
            }

            _logger.Info("收到DB1000.0地址等于1，开始处理工位一");

            // 读取RFID1数据（工位一数据从偏移2开始，读取80字节）
            var rfidBytes = await _rfidService.ReadRfid1DataAsync(0, 80);
            if (rfidBytes == null || rfidBytes.Length < 20)
            {
                _logger.Warn("工位一RFID读取失败");
                await HandleRfidError("DB1000.0", "DB1000.8", ct);
                return;
            }

            // 解析RFID数据（偏移2）
            var gearNumber = rfidBytes[2];
            var quantity = rfidBytes[3];
            var deviceId = System.Text.Encoding.ASCII.GetString(rfidBytes, 10, 10).Trim('\0', ' ');

            // 检查挡位号是否有效
            if (gearNumber == 0)
            {
                _logger.Warn($"工位一挡位号为0，RFID异常");
                await HandleRfidError("DB1000.0", "DB1000.8", ct);
                return;
            }

            // 获取挡位方向
            var direction = _mappingService.GetDirection("工位一", gearNumber);
            _logger.Info($"工位一 - 设备ID: {deviceId} | 挡位号: {gearNumber} | 方向: {direction} | 数量: {quantity}");

            // 清除标志位
            await _wePlcService.WriteInt16Async("DB1000.0", 0, ct);
            _logger.Info("清除工位一标志位信号");

            // 根据方向写入控制信号
            short controlSignal = direction switch
            {
                FlowDirection.Straight => 1,  // 直流
                FlowDirection.Side => 2,      // 侧流
                _ => 1                         // 默认直流
            };

            await _wePlcService.WriteInt16Async("DB1000.8", controlSignal, ct);
            _logger.Info($"DB1000.8工位一{direction}信号发送成功");

            // 触发事件
            OnFlowCompleted(new FlowCompletedEventArgs
            {
                Station = WorkStationType.Station1,
                GearNumber = gearNumber,
                DeviceId = deviceId,
                Quantity = quantity,
                Direction = direction,
                Timestamp = DateTime.Now
            });
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "处理工位一异常");
        }
    }

    /// <summary>
    /// 处理工位二的分流逻辑
    /// 对应原代码的 S7READ2() 方法
    /// </summary>
    private async Task ProcessStation2(CancellationToken ct)
    {
        try
        {
            // 读取DB1000.24标志位
            var flagValue = await _wePlcService.ReadInt16Async("DB1000.24", ct);
            if (flagValue != 1)
            {
                return;
            }

            _logger.Info("收到DB1000.24地址等于1，开始处理工位二");

            // 读取RFID2数据（工位二数据从偏移42开始，读取80字节）
            var rfidBytes = await _rfidService.ReadRfid2DataAsync(0, 80);
            if (rfidBytes == null || rfidBytes.Length < 60)
            {
                _logger.Warn("工位二RFID读取失败");
                await HandleRfidError("DB1000.24", "DB1000.32", ct);
                return;
            }

            // 解析RFID数据（偏移42）
            var gearNumber = rfidBytes[42];
            var quantity = rfidBytes[43];
            var deviceId = System.Text.Encoding.ASCII.GetString(rfidBytes, 50, 10).Trim('\0', ' ');

            // 检查挡位号是否有效
            if (gearNumber == 0)
            {
                _logger.Warn($"工位二挡位号为0，RFID异常");
                await HandleRfidError("DB1000.24", "DB1000.32", ct);
                return;
            }

            // 获取挡位方向
            var direction = _mappingService.GetDirection("工位二", gearNumber);
            _logger.Info($"工位二 - 设备ID: {deviceId} | 挡位号: {gearNumber} | 方向: {direction} | 数量: {quantity}");

            // 清除标志位
            await _wePlcService.WriteInt16Async("DB1000.24", 0, ct);
            _logger.Info("清除工位二标志位信号");

            // 根据方向写入控制信号
            short controlSignal = direction switch
            {
                FlowDirection.Straight => 1,  // 直流
                FlowDirection.Side => 2,      // 侧流
                _ => 1                         // 默认直流
            };

            await _wePlcService.WriteInt16Async("DB1000.32", controlSignal, ct);
            _logger.Info($"DB1000.32工位二{direction}信号发送成功");

            // 触发事件
            OnFlowCompleted(new FlowCompletedEventArgs
            {
                Station = WorkStationType.Station2,
                GearNumber = gearNumber,
                DeviceId = deviceId,
                Quantity = quantity,
                Direction = direction,
                Timestamp = DateTime.Now
            });
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "处理工位二异常");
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

    /// <summary>
    /// 触发分流完成事件
    /// </summary>
    private void OnFlowCompleted(FlowCompletedEventArgs e)
    {
        FlowCompleted?.Invoke(this, e);
    }
}

/// <summary>
/// 分流完成事件参数
/// </summary>
public class FlowCompletedEventArgs : EventArgs
{
    public WorkStationType Station { get; set; }
    public byte GearNumber { get; set; }
    public string DeviceId { get; set; } = string.Empty;
    public byte Quantity { get; set; }
    public FlowDirection Direction { get; set; }
    public DateTime Timestamp { get; set; }
}
