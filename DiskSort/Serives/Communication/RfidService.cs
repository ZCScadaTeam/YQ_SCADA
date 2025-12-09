using DiskSortMachine.APP.Config;
using DiskSortMachine.APP.Models;
using HslCommunication.ModBus;
using INET.Tools;
using System.Text;
using DiskSortMachine.APP.Services;
using ZC;
using ZC.IOC;
using ZC.TaskService;

namespace DiskSortMachine.APP.Serives.Communication;

/// <summary>
/// RFID读写服务
/// 支持2个RFID设备（Modbus TCP协议）
/// </summary>
public class RfidService : OpStationServiceBase
{
    private readonly AppLogger _logger;
    private readonly AutoPackageAppConfig _config;
    private readonly ModbusTcpNet _rfid1Client;
    private readonly ModbusTcpNet _rfid2Client;

    public RfidService(
        [Inject(Name = "@RFID")] AppLogger logger,
        AutoPackageAppConfig config)
        : base(logger)
    {
        _logger = logger;
        _config = config;

        // 创建RFID1客户端
        _rfid1Client = new ModbusTcpNet(
            _config.Rfid1.IpAddress,
            _config.Rfid1.Port,
            (byte)_config.Rfid1.SlaveId);
        _rfid1Client.ReceiveTimeOut = _config.Rfid1.Timeout;

        // 创建RFID2客户端
        _rfid2Client = new ModbusTcpNet(
            _config.Rfid2.IpAddress,
            _config.Rfid2.Port,
            (byte)_config.Rfid2.SlaveId);
        _rfid2Client.ReceiveTimeOut = _config.Rfid2.Timeout;
    }

    protected override async Task Main(CancellationTokenSource cts)
    {
        _logger.Info("RFID服务启动");

        // RFID服务不需要主循环，按需调用即可
        while (!cts.IsCancellationRequested)
        {
            await Task.Delay(1000, cts.Token);
        }

        _logger.Info("RFID服务停止");
    }

    protected override ValueTask<Result> OnDestroy(object? context = null, CancellationToken ctk = default)
    {
        _rfid1Client?.ConnectClose();
        _rfid2Client?.ConnectClose();
        return base.OnDestroy(context, ctk);
    }

    /// <summary>
    /// 读取RFID1数据
    /// 对应原代码的 TCP.ReadInputRegistersAsBytes(0, 80)
    /// </summary>
    public async Task<RfidData?> ReadRfid1Async(CancellationToken ct = default)
    {
        try
        {
            // 连接RFID1
            if (!_rfid1Client.IsSocketError)
            {
                var connectResult = _rfid1Client.ConnectServer();
                if (!connectResult.IsSuccess)
                {
                    _logger.Error($"RFID1连接失败: {connectResult.Message}");
                    return null;
                }
            }

            // 读取80个字节（40个寄存器）
            var result = await _rfid1Client.ReadAsync("0", 40);
            if (!result.IsSuccess)
            {
                _logger.Error($"RFID1读取失败: {result.Message}");
                return null;
            }

            // 解析数据
            var data = ParseRfidData(result.Content, 2); // 工位一数据从偏移2开始
            return data;
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "读取RFID1异常");
            return null;
        }
    }

    /// <summary>
    /// 读取RFID2数据
    /// 对应原代码的 TCP.ReadInputRegistersAsBytes(0, 80)
    /// </summary>
    public async Task<RfidData?> ReadRfid2Async(CancellationToken ct = default)
    {
        try
        {
            // 连接RFID2
            if (!_rfid2Client.IsSocketError)
            {
                var connectResult = _rfid2Client.ConnectServer();
                if (!connectResult.IsSuccess)
                {
                    _logger.Error($"RFID2连接失败: {connectResult.Message}");
                    return null;
                }
            }

            // 读取80个字节（40个寄存器）
            var result = await _rfid2Client.ReadAsync("0", 40);
            if (!result.IsSuccess)
            {
                _logger.Error($"RFID2读取失败: {result.Message}");
                return null;
            }

            // 解析数据
            var data = ParseRfidData(result.Content, 42); // 工位二数据从偏移42开始
            return data;
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "读取RFID2异常");
            return null;
        }
    }

    /// <summary>
    /// 读取RFID数据（通用方法，支持指定偏移量）
    /// </summary>
    /// <param name="rfidNumber">RFID编号（1或2）</param>
    /// <param name="offset">数据偏移量</param>
    /// <param name="ct">取消令牌</param>
    public async Task<RfidData?> ReadRfidDataAsync(int rfidNumber, int offset, CancellationToken ct = default)
    {
        try
        {
            var client = rfidNumber == 1 ? _rfid1Client : _rfid2Client;
            var config = rfidNumber == 1 ? _config.Rfid1 : _config.Rfid2;

            // 连接RFID
            if (!client.IsSocketError)
            {
                var connectResult = client.ConnectServer();
                if (!connectResult.IsSuccess)
                {
                    _logger.Error($"RFID{rfidNumber}连接失败: {connectResult.Message}");
                    return null;
                }
            }

            // 根据offset计算需要读取的寄存器数量
            // offset是字节偏移，需要转换为寄存器数量
            var registerCount = (ushort)((offset + 20) / 2); // 至少读取到设备ID结束
            if (registerCount < 40) registerCount = 40; // 最少读取40个寄存器（80字节）
            if (registerCount > 50) registerCount = 50; // 最多读取50个寄存器（100字节）

            // 读取数据
            var result = await client.ReadAsync("0", registerCount);
            if (!result.IsSuccess)
            {
                _logger.Error($"RFID{rfidNumber}读取失败: {result.Message}");
                return null;
            }

            // 解析数据
            var data = ParseRfidData(result.Content, offset);
            return data;
        }
        catch (Exception ex)
        {
            _logger.Error(ex, $"读取RFID{rfidNumber}异常");
            return null;
        }
    }

    /// <summary>
    /// 解析RFID数据
    /// </summary>
    /// <param name="dataBytes">原始字节数组</param>
    /// <param name="offset">数据偏移量</param>
    private RfidData? ParseRfidData(byte[] dataBytes, int offset)
    {
        try
        {
            if (dataBytes.Length < offset + 18)
            {
                _logger.Warn($"RFID数据长度不足: {dataBytes.Length}, 需要至少 {offset + 18}");
                return null;
            }

            // 解析挡位号（1字节）
            var gearNumber = dataBytes[offset];

            // 解析数量（1字节）
            var quantity = dataBytes[offset + 1];

            // 解析设备ID（10字节，ASCII编码）
            var deviceIdBytes = dataBytes.AsSpan(offset + 8, 10);
            var deviceId = Encoding.ASCII.GetString(deviceIdBytes).Trim('\0', ' ');

            return new RfidData
            {
                GearNumber = gearNumber,
                Quantity = quantity,
                DeviceId = deviceId,
                Timestamp = DateTime.Now
            };
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "解析RFID数据异常");
            return null;
        }
    }

    /// <summary>
    /// 测试RFID连接
    /// </summary>
    public async Task<bool> TestRfid1ConnectionAsync()
    {
        try
        {
            var result = _rfid1Client.ConnectServer();
            if (result.IsSuccess)
            {
                _logger.Info("RFID1连接测试成功");
                return true;
            }
            else
            {
                _logger.Error($"RFID1连接测试失败: {result.Message}");
                return false;
            }
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "RFID1连接测试异常");
            return false;
        }
    }

    /// <summary>
    /// 测试RFID2连接
    /// </summary>
    public async Task<bool> TestRfid2ConnectionAsync()
    {
        try
        {
            var result = _rfid2Client.ConnectServer();
            if (result.IsSuccess)
            {
                _logger.Info("RFID2连接测试成功");
                return true;
            }
            else
            {
                _logger.Error($"RFID2连接测试失败: {result.Message}");
                return false;
            }
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "RFID2连接测试异常");
            return false;
        }
    }
}

/// <summary>
/// RFID数据模型
/// </summary>
public class RfidData
{
    /// <summary>
    /// 挡位号
    /// </summary>
    public byte GearNumber { get; set; }

    /// <summary>
    /// 数量
    /// </summary>
    public byte Quantity { get; set; }

    /// <summary>
    /// 设备ID
    /// </summary>
    public string DeviceId { get; set; } = string.Empty;

    /// <summary>
    /// 读取时间戳
    /// </summary>
    public DateTime Timestamp { get; set; }
}
