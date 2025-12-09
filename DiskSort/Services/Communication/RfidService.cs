using DiskSortMachine.APP.Config;
using DiskSortMachine.APP.Models;
using DiskSortMachine.APP.Services;
using HslCommunication.ModBus;
using INET.Tools;
using System.Text;
using ZC.IOC;

namespace DiskSortMachine.APP.Services.Communication;

/// <summary>
/// RFID服务
/// </summary>
public class RfidService : OpStationServiceBase
{
    private readonly ModbusTcpNet _rfid1;
    private readonly ModbusTcpNet _rfid2;
    private readonly AutoPackageAppConfig _appConfig;
    
    public RfidService(
        [Inject(Name = "@RFID")] AppLogger logger,
        AutoPackageAppConfig appConfig) 
        : base(logger)
    {
        _appConfig = appConfig;
        
        // 初始化RFID1
        _rfid1 = new ModbusTcpNet(
            appConfig.Rfid1.IpAddress, 
            appConfig.Rfid1.Port, 
            (byte)appConfig.Rfid1.SlaveId);
        
        // 初始化RFID2
        _rfid2 = new ModbusTcpNet(
            appConfig.Rfid2.IpAddress, 
            appConfig.Rfid2.Port, 
            (byte)appConfig.Rfid2.SlaveId);
    }
    
    protected override async Task Main(CancellationTokenSource cts)
    {
        // RFID服务不需要主循环，按需调用
        while (!cts.IsCancellationRequested)
        {
            await Task.Delay(1000, cts.Token);
        }
    }
    
    /// <summary>
    /// 读取RFID1数据
    /// </summary>
    public async Task<byte[]> ReadRfid1DataAsync(int startAddress, int length)
    {
        var result = await Task.Run(() => 
            _rfid1.Read($"X=3;{startAddress}", (ushort)length));
        
        if (!result.IsSuccess)
        {
            Logger.Error($"RFID1读取失败: {result.Message}");
            throw new Exception($"RFID1读取失败: {result.Message}");
        }
        
        return result.Content;
    }
    
    /// <summary>
    /// 读取RFID2数据
    /// </summary>
    public async Task<byte[]> ReadRfid2DataAsync(int startAddress, int length)
    {
        var result = await Task.Run(() => 
            _rfid2.Read($"X=3;{startAddress}", (ushort)length));
        
        if (!result.IsSuccess)
        {
            Logger.Error($"RFID2读取失败: {result.Message}");
            throw new Exception($"RFID2读取失败: {result.Message}");
        }
        
        return result.Content;
    }
    
    /// <summary>
    /// 从RFID1读取包裹信息
    /// </summary>
    public async Task<PackageInfo> ReadPackageInfoFromRfid1Async(int offset)
    {
        var data = await ReadRfid1DataAsync(0, offset + 100);
        return ParsePackageInfo(data, offset);
    }
    
    /// <summary>
    /// 从RFID2读取包裹信息
    /// </summary>
    public async Task<PackageInfo> ReadPackageInfoFromRfid2Async(int offset)
    {
        var data = await ReadRfid2DataAsync(0, offset + 100);
        return ParsePackageInfo(data, offset);
    }
    
    /// <summary>
    /// 解析包裹信息
    /// </summary>
    private PackageInfo ParsePackageInfo(byte[] data, int offset)
    {
        if (data.Length < offset + 22)
        {
            throw new Exception($"数据长度不足: {data.Length}, 需要: {offset + 22}");
        }
        
        var binNumber = data[offset];
        var quantity = data[offset + 1];
        var barcode = Encoding.ASCII.GetString(data, offset + 10, 10).Trim('\0');
        var pipelineName = Encoding.ASCII.GetString(data, offset + 20, 1);
        var sideCode = Encoding.ASCII.GetString(data, offset + 21, 1);
        
        Logger.Debug($"解析RFID数据: Bin={binNumber}, Qty={quantity}, Barcode={barcode}, Line={pipelineName}, Side={sideCode}");
        
        return new PackageInfo
        {
            BinNumber = binNumber,
            Quantity = quantity,
            Barcode = barcode,
            PipelineName = pipelineName,
            SideCode = sideCode,
            Timestamp = DateTime.Now
        };
    }
    
    /// <summary>
    /// 写入RFID1数据
    /// </summary>
    public async Task<bool> WriteRfid1DataAsync(int startAddress, byte[] data)
    {
        // 将字节数组转换为寄存器数组
        var registers = new ushort[data.Length / 2 + (data.Length % 2)];
        for (int i = 0; i < data.Length; i += 2)
        {
            if (i + 1 < data.Length)
            {
                registers[i / 2] = (ushort)((data[i] << 8) | data[i + 1]);
            }
            else
            {
                registers[i / 2] = (ushort)(data[i] << 8);
            }
        }
        
        var result = await Task.Run(() => 
            _rfid1.Write($"X=3;{startAddress}", registers));
        
        if (!result.IsSuccess)
        {
            Logger.Error($"RFID1写入失败: {result.Message}");
        }
        
        return result.IsSuccess;
    }
}
