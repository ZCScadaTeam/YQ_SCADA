using DiskSortMachine.APP.Config;
using DiskSortMachine.APP.Models.Enums;
using DiskSortMachine.APP.Serives.MES;
using DiskSortMachine.APP.Services.Communication;
using INET.Tools;
using ZC.IOC;

namespace DiskSortMachine.APP.Services.Business;

/// <summary>
/// 工位三服务
/// 处理工位三的4个位置（DB1000.48/50/52/54）
/// 包含MES拦截逻辑
/// </summary>
public class Station3Service : OpStationServiceBase
{
    private readonly AppLogger _logger;
    private readonly WePlcService _wePlcService;
    private readonly RfidService _rfidService;
    private readonly GearMappingService _mappingService;
    private readonly MesInterceptionService _mesInterceptionService;
    private readonly AutoPackageAppConfig _config;

    // 事件：工位三处理完成
    public event EventHandler<Station3CompletedEventArgs>? Station3Completed;

    public Station3Service(
        [Inject(Name = "@Station3")] AppLogger logger,
        WePlcService wePlcService,
        RfidService rfidService,
        GearMappingService mappingService,
        MesInterceptionService mesInterceptionService,
        AutoPackageAppConfig config)
        : base(logger)
    {
        _logger = logger;
        _wePlcService = wePlcService;
        _rfidService = rfidService;
        _mappingService = mappingService;
        _mesInterceptionService = mesInterceptionService;
        _config = config;
    }

    protected override async Task Main(CancellationTokenSource cts)
    {
        _logger.Info("工位三服务启动");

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

                // 处理工位三的4个位置
                await ProcessPosition1(cts.Token);  // DB1000.48 -> DB1000.56
                await ProcessPosition2(cts.Token);  // DB1000.50 -> DB1000.58
                await ProcessPosition3(cts.Token);  // DB1000.52 -> DB1000.60
                await ProcessPosition4(cts.Token);  // DB1000.54 -> DB1000.62

                await Task.Delay(100, cts.Token);
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "工位三服务异常");
                await Task.Delay(1000, cts.Token);
            }
        }

        _logger.Info("工位三服务停止");
    }

    /// <summary>
    /// 处理工位三位置1
    /// 对应原代码的 A171() 方法
    /// </summary>
    private async Task ProcessPosition1(CancellationToken ct)
    {
        await ProcessStation3Position(
            flagAddress: "DB1000.48",
            controlAddress: "DB1000.56",
            rfidOffset: 142,
            position: 1,
            ct);
    }

    /// <summary>
    /// 处理工位三位置2
    /// 对应原代码的 A172() 方法
    /// </summary>
    private async Task ProcessPosition2(CancellationToken ct)
    {
        await ProcessStation3Position(
            flagAddress: "DB1000.50",
            controlAddress: "DB1000.58",
            rfidOffset: 102,
            position: 2,
            ct);
    }

    /// <summary>
    /// 处理工位三位置3
    /// 对应原代码的 A173() 方法
    /// </summary>
    private async Task ProcessPosition3(CancellationToken ct)
    {
        await ProcessStation3Position(
            flagAddress: "DB1000.52",
            controlAddress: "DB1000.60",
            rfidOffset: 82,
            position: 3,
            ct);
    }

    /// <summary>
    /// 处理工位三位置4
    /// 对应原代码的 A174() 方法
    /// 注意：位置4使用RFID2，不是RFID1
    /// </summary>
    private async Task ProcessPosition4(CancellationToken ct)
    {
        await ProcessStation3Position4(
            flagAddress: "DB1000.54",
            controlAddress: "DB1000.62",
            rfidOffset: 2,
            position: 4,
            ct);
    }

    /// <summary>
    /// 处理工位三的通用逻辑
    /// </summary>
    private async Task ProcessStation3Position(
        string flagAddress,
        string controlAddress,
        int rfidOffset,
        int position,
        CancellationToken ct)
    {
        try
        {
            // 读取标志位
            var flagValue = await _wePlcService.ReadInt16Async(flagAddress, ct);
            if (flagValue != 1)
            {
                return;
            }

            _logger.Info($"收到{flagAddress}信号，开始处理工位三位置{position}");

            // 清除DB1000.72（预清除，仅位置1需要）
            if (position == 1)
            {
                await _wePlcService.WriteInt16Async("DB1000.72", 0, ct);
            }

            // 读取RFID数据（根据offset读取不同位置）
            var rfidData = await ReadRfidDataByOffset(rfidOffset, ct);
            if (rfidData == null)
            {
                _logger.Warn($"工位三位置{position} RFID读取失败");
                return;
            }

            var gearNumber = rfidData.Value.GearNumber;
            var quantity = rfidData.Value.Quantity;
            var deviceId = rfidData.Value.DeviceId;

            // 检查挡位号是否有效
            if (gearNumber == 0)
            {
                _logger.Warn($"工位三位置{position}挡位号为0，跳过处理");
                return;
            }

            _logger.Info($"工位三位置{position} - 设备ID: {deviceId} | 挡位号: {gearNumber} | 数量: {quantity}");

            // 获取挡位方向
            var direction = _mappingService.GetDirection("工位三", gearNumber);

            // 清除标志位
            await _wePlcService.WriteInt16Async(flagAddress, 0, ct);
            _logger.Info($"工位三位置{position}读码完成");

            // 根据方向处理
            short controlSignal;
            if (direction == FlowDirection.Straight)
            {
                // 直流
                controlSignal = 1;
                await _wePlcService.WriteInt16Async(controlAddress, controlSignal, ct);
                _logger.Info($"{controlAddress}工位三位置{position}直流信号成功");
            }
            else if (direction == FlowDirection.Side)
            {
                // 侧流 - 需要调用MES拦截接口判断
                var needIntercept = await _mesInterceptionService.CheckInterceptionAsync(
                    gearNumber,
                    deviceId,
                    quantity,
                    $"工位三位置{position}",
                    ct);

                if (needIntercept)
                {
                    // MES判断需要拦截 -> 侧流
                    controlSignal = 2;
                    await _wePlcService.WriteInt16Async(controlAddress, controlSignal, ct);
                    _logger.Info($"{controlAddress}工位三位置{position}侧流信号（MES拦截）");
                }
                else
                {
                    // MES判断不需要拦截 -> 直流
                    controlSignal = 1;
                    await _wePlcService.WriteInt16Async(controlAddress, controlSignal, ct);
                    _logger.Info($"{controlAddress}工位三位置{position}直流信号（MES放行）");
                }
            }
            else
            {
                // 未配置方向，默认直流
                controlSignal = 1;
                await _wePlcService.WriteInt16Async(controlAddress, controlSignal, ct);
                _logger.Info($"映射文件未配置此bin号方向，统一直流！{controlAddress}工位三位置{position}直流信号成功");
            }

            // 触发事件
            OnStation3Completed(new Station3CompletedEventArgs
            {
                Position = position,
                GearNumber = gearNumber,
                DeviceId = deviceId,
                Quantity = quantity,
                Direction = direction,
                ControlSignal = controlSignal,
                Timestamp = DateTime.Now
            });
        }
        catch (Exception ex)
        {
            _logger.Error(ex, $"处理工位三位置{position}异常");
        }
    }

    /// <summary>
    /// 根据偏移量读取RFID数据
    /// 工位三使用RFID1，但数据在不同的偏移位置
    /// </summary>
    private async Task<(byte GearNumber, byte Quantity, string DeviceId)?> ReadRfidDataByOffset(int offset, CancellationToken ct)
    {
        try
        {
            // 工位三的4个位置都使用RFID1，但数据偏移不同
            // 位置1: offset=142
            // 位置2: offset=102
            // 位置3: offset=62
            // 位置4: offset=22
            
            // 读取RFID1数据（读取足够的字节以包含offset位置的数据）
            var rfidBytes = await _rfidService.ReadRfid1DataAsync(0, offset + 20);
            if (rfidBytes == null || rfidBytes.Length < offset + 18)
            {
                _logger.Error($"RFID数据长度不足，offset={offset}");
                return null;
            }
            
            // 解析RFID数据
            var gearNumber = rfidBytes[offset];
            var quantity = rfidBytes[offset + 1];
            var deviceId = System.Text.Encoding.ASCII.GetString(rfidBytes, offset + 8, 10).Trim('\0', ' ');
            
            return (gearNumber, quantity, deviceId);
        }
        catch (Exception ex)
        {
            _logger.Error(ex, $"读取RFID数据失败，offset={offset}");
            return null;
        }
    }

    /// <summary>
    /// 处理工位三位置4的特殊逻辑（使用RFID2）
    /// </summary>
    private async Task ProcessStation3Position4(
        string flagAddress,
        string controlAddress,
        int rfidOffset,
        int position,
        CancellationToken ct)
    {
        try
        {
            // 读取标志位
            var flagValue = await _wePlcService.ReadInt16Async(flagAddress, ct);
            if (flagValue != 1)
            {
                return;
            }

            _logger.Info($"收到{flagAddress}信号，开始处理工位三位置{position}");

            // 读取RFID2数据（位置4使用RFID2，不是RFID1）
            var rfidData = await ReadRfid2DataByOffset(rfidOffset, ct);
            if (rfidData == null)
            {
                _logger.Warn($"工位三位置{position} RFID2读取失败");
                return;
            }

            var gearNumber = rfidData.Value.GearNumber;
            var quantity = rfidData.Value.Quantity;
            var deviceId = rfidData.Value.DeviceId;

            // 检查挡位号是否有效
            if (gearNumber == 0)
            {
                _logger.Warn($"工位三位置{position}挡位号为0，跳过处理");
                return;
            }

            _logger.Info($"工位三位置{position} - 设备ID: {deviceId} | 挡位号: {gearNumber} | 数量: {quantity}");

            // 获取挡位方向
            var direction = _mappingService.GetDirection("工位三", gearNumber);

            // 清除标志位
            await _wePlcService.WriteInt16Async(flagAddress, 0, ct);
            _logger.Info($"工位三位置{position}读码完成");

            // 根据方向处理
            short controlSignal;
            if (direction == FlowDirection.Straight)
            {
                // 直流
                controlSignal = 1;
                await _wePlcService.WriteInt16Async(controlAddress, controlSignal, ct);
                _logger.Info($"{controlAddress}工位三位置{position}直流信号成功");
            }
            else if (direction == FlowDirection.Side)
            {
                // 侧流 - 需要调用MES拦截接口判断
                var needIntercept = await _mesInterceptionService.CheckInterceptionAsync(
                    gearNumber,
                    deviceId,
                    quantity,
                    $"工位三位置{position}",
                    ct);

                if (needIntercept)
                {
                    // MES判断需要拦截 -> 侧流
                    controlSignal = 2;
                    await _wePlcService.WriteInt16Async(controlAddress, controlSignal, ct);
                    _logger.Info($"{controlAddress}工位三位置{position}侧流信号（MES拦截）");
                }
                else
                {
                    // MES判断不需要拦截 -> 直流
                    controlSignal = 1;
                    await _wePlcService.WriteInt16Async(controlAddress, controlSignal, ct);
                    _logger.Info($"{controlAddress}工位三位置{position}直流信号（MES放行）");
                }
            }
            else
            {
                // 未配置方向，默认直流
                controlSignal = 1;
                await _wePlcService.WriteInt16Async(controlAddress, controlSignal, ct);
                _logger.Info($"映射文件未配置此bin号方向，统一直流！{controlAddress}工位三位置{position}直流信号成功");
            }

            // 触发事件
            OnStation3Completed(new Station3CompletedEventArgs
            {
                Position = position,
                GearNumber = gearNumber,
                DeviceId = deviceId,
                Quantity = quantity,
                Direction = direction,
                ControlSignal = controlSignal,
                Timestamp = DateTime.Now
            });
        }
        catch (Exception ex)
        {
            _logger.Error(ex, $"处理工位三位置{position}异常");
        }
    }

    /// <summary>
    /// 根据偏移量读取RFID2数据（用于位置4）
    /// </summary>
    private async Task<(byte GearNumber, byte Quantity, string DeviceId)?> ReadRfid2DataByOffset(int offset, CancellationToken ct)
    {
        try
        {
            // 位置4使用RFID2，偏移2
            var rfidBytes = await _rfidService.ReadRfid2DataAsync(0, offset + 20);
            if (rfidBytes == null || rfidBytes.Length < offset + 18)
            {
                _logger.Error($"RFID2数据长度不足，offset={offset}");
                return null;
            }
            
            // 解析RFID数据
            var gearNumber = rfidBytes[offset];
            var quantity = rfidBytes[offset + 1];
            var deviceId = System.Text.Encoding.ASCII.GetString(rfidBytes, offset + 8, 10).Trim('\0', ' ');
            
            return (gearNumber, quantity, deviceId);
        }
        catch (Exception ex)
        {
            _logger.Error(ex, $"读取RFID2数据失败，offset={offset}");
            return null;
        }
    }

    /// <summary>
    /// 触发工位三完成事件
    /// </summary>
    private void OnStation3Completed(Station3CompletedEventArgs e)
    {
        Station3Completed?.Invoke(this, e);
    }
}

/// <summary>
/// 工位三完成事件参数
/// </summary>
public class Station3CompletedEventArgs : EventArgs
{
    public int Position { get; set; }
    public byte GearNumber { get; set; }
    public string DeviceId { get; set; } = string.Empty;
    public byte Quantity { get; set; }
    public FlowDirection Direction { get; set; }
    public short ControlSignal { get; set; }
    public DateTime Timestamp { get; set; }
}
