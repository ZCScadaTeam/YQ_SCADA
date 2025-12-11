using DiskSortMachine.APP.Services.Communication;
using INET.Tools;
using ZC.IOC;

namespace DiskSortMachine.APP.Services.Business;

/// <summary>
/// 自动收包机PLC NG请求服务
/// 对应老程序的NG请求码()方法
/// 包含FID设备写入功能
/// </summary>
public class AutoPlcNgRequestService : OpStationServiceBase
{
    private readonly AppLogger _logger;
    private readonly AutoPlcService _autoPlcService;
    private readonly RfidService _rfidService;

    /// <summary>
    /// NG写入处理事件
    /// </summary>
    public event EventHandler<NgWriteEventArgs>? NgWriteProcessed;

    public AutoPlcNgRequestService(
        [Inject(Name = "@AutoPlcNgRequest")] AppLogger logger,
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
        _logger.Info("自动收包机PLC NG请求服务启动");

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

                // 处理NG请求
                await ProcessNgRequest(cts.Token);

                await Task.Delay(500, cts.Token);
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "自动收包机PLC NG请求服务异常");
                await Task.Delay(1000, cts.Token);
            }
        }

        _logger.Info("自动收包机PLC NG请求服务停止");
    }

    /// <summary>
    /// 处理NG请求 - 对应老程序NG请求码()
    /// 触发：DB1001.792 = 1
    /// 读取：DB1001.800（数据字符串）
    /// 功能：写入FID设备（档位号、数量、流水ID、线别）
    /// 响应：DB1001.796 = 1（成功）或 2（失败）
    /// </summary>
    private async Task ProcessNgRequest(CancellationToken ct)
    {
        try
        {
            // 读取DB1001.792标志位
            var flagValue = await _autoPlcService.ReadInt32Async("DB1001.792", ct);
            if (flagValue != 1)
            {
                return;
            }

            _logger.Info("收到NG请求码 DB1001.792=1");

            // 读取数据字符串（DB1001.800）
            // 西门子PLC STRING类型：前2字节是长度信息，后面是字符数据
            // 数据格式："挡位号,数量,设备ID,线别,侧边" 约30字符，使用默认254长度
            var dataString = await _autoPlcService.ReadStringAsync("DB1001.800", 254, ct);
            _logger.Info($"读取DB1001.800数据：{dataString}");

            // 清除标志位
            await _autoPlcService.WriteInt32Async("DB1001.792", 0, ct);
            _logger.Info("DB1001.792 清除标志位成功");

            // 解析并写入FID
            var success = await ProcessAndWriteFid(dataString, ct);

            if (success)
            {
                // 写入成功响应
                await _autoPlcService.WriteInt32Async("DB1001.796", 1, ct);
                _logger.Info("DB1001.796 告知PLC结果OK");
            }
            else
            {
                // 写入失败响应
                await _autoPlcService.WriteInt32Async("DB1001.796", 2, ct);
                _logger.Warn("DB1001.796 告知PLC结果NG 写入失败");
                
                // 确保标志位清除
                await _autoPlcService.WriteInt32Async("DB1001.792", 0, ct);
                _logger.Info("792 NG请求标志位清除成功");
            }
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "处理NG请求异常");
        }
    }

    /// <summary>
    /// 解析数据并写入FID设备
    /// </summary>
    private async Task<bool> ProcessAndWriteFid(string rawData, CancellationToken ct)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(rawData))
            {
                _logger.Warn("原始数据为空，无法写入FID");
                return false;
            }

            // 解析数据：格式为 "挡位号,数量,设备ID,线别,侧边"
            var dataItems = rawData.Split(new char[] { ',' }, StringSplitOptions.RemoveEmptyEntries);
            if (dataItems.Length < 4)
            {
                _logger.Warn($"数据项不足（需至少4项，实际{dataItems.Length}项）：{string.Join(",", dataItems)}");
                return false;
            }

            var deviceId = dataItems[2].Trim();
            var line = dataItems[3].Trim();
            string side = dataItems.Length >= 5 ? dataItems[4].Trim() : "";
            
            // 组合线别和侧边
            var lineCode = side + line;

            if (!byte.TryParse(dataItems[0].Trim(), out var gearNumber))
            {
                _logger.Warn("第1项数据（档位号）无法转换为byte类型");
                return false;
            }

            if (!byte.TryParse(dataItems[1].Trim(), out var quantity))
            {
                _logger.Warn("第2项数据（数量）无法转换为byte类型");
                return false;
            }

            _logger.Info($"准备写入FID：档位号={gearNumber}, 数量={quantity}, 设备ID={deviceId}, 线别={lineCode}");

            // 写入FID设备（使用RfidService的FID功能）
            var success = await Task.Run(() => 
                _rfidService.WriteFidCompleteData(gearNumber, quantity, deviceId, lineCode), ct);

            if (success)
            {
                _logger.Info("MES数据写入FID设备完成");
            }
            else
            {
                _logger.Error("MES数据写入FID设备失败");
            }

            // 触发事件通知UI
            NgWriteProcessed?.Invoke(this, new NgWriteEventArgs
            {
                GearNumber = gearNumber,
                Quantity = quantity,
                DeviceId = deviceId,
                LineCode = lineCode,
                Success = success,
                Message = success ? "FID写入成功" : "FID写入失败"
            });

            return success;
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "解析数据并写入FID异常");
            return false;
        }
    }
}


/// <summary>
/// NG写入事件参数
/// </summary>
public class NgWriteEventArgs : EventArgs
{
    public byte GearNumber { get; set; }
    public byte Quantity { get; set; }
    public string DeviceId { get; set; } = string.Empty;
    public string LineCode { get; set; } = string.Empty;
    public bool Success { get; set; }
    public string? Message { get; set; }
}
