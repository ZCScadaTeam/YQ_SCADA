using DiskSortMachine.APP.Config;
using DiskSortMachine.APP.Models;
using DiskSortMachine.APP.Services;
using HslCommunication.ModBus;
using INET.Tools;
using System.Text;
using ZC.IOC;

namespace DiskSortMachine.APP.Services.Communication;

/// <summary>
/// RFID服务（包含RFID1、RFID2和FID设备）
/// </summary>
public class RfidService : OpStationServiceBase
{
    private readonly ModbusTcpNet _rfid1;
    private readonly ModbusTcpNet _rfid2;
    private ModbusTcpNet? _fidClient;
    private readonly AutoPackageAppConfig _appConfig;
    private readonly object _fidLock = new object();
    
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
        
        // 初始化RFID2（同时用作FID设备）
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
    /// 使用功能码4（ReadInputRegisters）读取输入寄存器
    /// </summary>
    public async Task<byte[]> ReadRfid1DataAsync(int startAddress, int length)
    {
        // 老程序使用ReadInputRegisters（功能码4），对应HSL的X=4
        var result = await Task.Run(() => 
            _rfid1.Read($"X=4;{startAddress}", (ushort)length));
        
        if (!result.IsSuccess)
        {
            Logger.Error($"RFID1读取失败: {result.Message}");
            throw new Exception($"RFID1读取失败: {result.Message}");
        }
        
        return result.Content;
    }
    
    /// <summary>
    /// 读取RFID2数据
    /// 使用功能码4（ReadInputRegisters）读取输入寄存器
    /// </summary>
    public async Task<byte[]> ReadRfid2DataAsync(int startAddress, int length)
    {
        // 老程序使用ReadInputRegisters（功能码4），对应HSL的X=4
        var result = await Task.Run(() => 
            _rfid2.Read($"X=4;{startAddress}", (ushort)length));
        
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
    /// 数据布局：挡位号(X) + 数量(X+1) + 保留(X+2~X+7) + 设备ID(X+8~X+17) + 线别(X+18) + 侧边(X+19)
    /// </summary>
    private PackageInfo ParsePackageInfo(byte[] data, int offset)
    {
        if (data.Length < offset + 18)
        {
            throw new Exception($"数据长度不足: {data.Length}, 需要: {offset + 18}");
        }
        
        var binNumber = data[offset];
        var quantity = data[offset + 1];
        var barcode = Encoding.ASCII.GetString(data, offset + 8, 10).Trim('\0');
        
        // 线别和侧边可能不存在
        var pipelineName = "";
        var sideCode = "";
        
        if (data.Length >= offset + 19)
        {
            pipelineName = Encoding.ASCII.GetString(data, offset + 18, 1).Trim('\0');
        }
        
        if (data.Length >= offset + 20)
        {
            sideCode = Encoding.ASCII.GetString(data, offset + 19, 1).Trim('\0');
        }
        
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
    
    #region FID设备功能（使用RFID2连接）
    
    /// <summary>
    /// 确保FID连接（FID设备使用RFID2的连接）
    /// </summary>
    private bool EnsureFidConnection()
    {
        lock (_fidLock)
        {
            try
            {
                if (_fidClient == null)
                {
                    // FID设备使用RFID2的配置
                    _fidClient = _rfid2;
                    Logger.Info($"FID设备初始化：使用RFID2连接 {_appConfig.Rfid2.IpAddress}:{_appConfig.Rfid2.Port}, SlaveId={_appConfig.Rfid2.SlaveId}");
                    
                    // HSL库的ModbusTcpNet可能需要显式连接（虽然通常是自动连接的）
                    // 但为了与老程序保持一致，我们测试一下连接
                    var testResult = _fidClient.Read("X=3;0", 1);
                    if (testResult.IsSuccess)
                    {
                        Logger.Info("FID设备连接测试成功");
                        return true;
                    }
                    else
                    {
                        Logger.Error($"FID设备连接测试失败: {testResult.Message}");
                        Logger.Error($"  请检查: 1) RFID2设备是否在线 2) IP地址是否正确 3) 端口是否正确 4) SlaveId是否正确");
                        return false;
                    }
                }
                
                // 已初始化，直接返回true（避免每次都测试连接，影响性能）
                // HSL库会自动管理连接状态
                Logger.Debug("FID设备已初始化");
                return true;
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "FID连接检查异常");
                return false;
            }
        }
    }
    
    /// <summary>
    /// 写入档位号和数量到FID
    /// 寄存器1：高字节=档位号，低字节=数量
    /// </summary>
    public bool WriteFidGearAndQuantity(byte gearNumber, byte quantity)
    {
        Logger.Debug($"开始写入FID档位号和数量: 档位号={gearNumber}, 数量={quantity}");
        
        if (!EnsureFidConnection())
        {
            Logger.Warn("写入档位号和数量失败：FID设备未连接");
            return false;
        }
        
        try
        {
            // 组合为一个寄存器值：高字节=档位号，低字节=数量
            ushort registerValue = (ushort)((gearNumber << 8) | quantity);
            
            Logger.Debug($"寄存器值计算: ({gearNumber} << 8) | {quantity} = 0x{registerValue:X4} ({registerValue})");
            Logger.Debug($"写入地址: X=3;1 (功能码3=保持寄存器, 起始地址1)");
            
            var result = _fidClient!.Write("X=3;1", new ushort[] { registerValue });
            
            Logger.Debug($"写入结果: IsSuccess={result.IsSuccess}, Message={result.Message}, ErrorCode={result.ErrorCode}");
            
            if (result.IsSuccess)
            {
                Logger.Info($"FID档位号{gearNumber}、数量{quantity}写入成功 (寄存器值=0x{registerValue:X4})");
                return true;
            }
            
            Logger.Error($"FID写入失败: {result.Message} (ErrorCode={result.ErrorCode})");
            Logger.Error($"  档位号={gearNumber}, 数量={quantity}, 寄存器值=0x{registerValue:X4}");
            return false;
        }
        catch (Exception ex)
        {
            Logger.Error(ex, $"写入FID档位号和数量异常: 档位号={gearNumber}, 数量={quantity}");
            return false;
        }
    }
    
    /// <summary>
    /// 写入流水ID到FID（10字节）
    /// 寄存器5-9：每个寄存器2字节，共10字节
    /// </summary>
    public bool WriteFidFlowId(byte[] flowIdBytes)
    {
        if (!EnsureFidConnection())
        {
            Logger.Warn("写入流水ID失败：FID设备未连接");
            return false;
        }
        
        if (flowIdBytes == null || flowIdBytes.Length != 10)
        {
            Logger.Warn($"流水ID长度错误（需10字节，实际{flowIdBytes?.Length ?? 0}字节）！");
            return false;
        }
        
        try
        {
            var flowIdStr = Encoding.ASCII.GetString(flowIdBytes);
            Logger.Debug($"待写入FID流水ID：{flowIdStr}");
            
            // 转换为5个寄存器
            ushort[] registers = new ushort[5];
            for (int i = 0; i < 5; i++)
            {
                int byteIndex = i * 2;
                registers[i] = (ushort)((flowIdBytes[byteIndex] << 8) | flowIdBytes[byteIndex + 1]);
            }
            
            var result = _fidClient!.Write("X=3;5", registers);
            if (result.IsSuccess)
            {
                Logger.Info($"FID流水ID写入成功：{flowIdStr}");
                return true;
            }
            
            Logger.Warn($"FID流水ID写入失败：{result.Message}");
            return false;
        }
        catch (Exception ex)
        {
            Logger.Error(ex, "写入FID流水ID异常");
            return false;
        }
    }
    
    /// <summary>
    /// 写入线别到FID（最多3字节）
    /// 寄存器10-11：最多3字节
    /// </summary>
    public bool WriteFidLineCode(byte[] lineBytes)
    {
        if (!EnsureFidConnection())
        {
            Logger.Warn("写入线别失败：FID设备未连接");
            return false;
        }
        
        if (lineBytes == null || lineBytes.Length == 0)
        {
            Logger.Warn("线别字节数组不能为空！");
            return false;
        }
        
        try
        {
            // 截取最多3字节并填充到3字节
            var actualBytes = new byte[3];
            int copyLength = Math.Min(lineBytes.Length, 3);
            Array.Copy(lineBytes, 0, actualBytes, 0, copyLength);
            
            var lineCode = Encoding.ASCII.GetString(actualBytes).TrimEnd('\0');
            Logger.Debug($"待写入FID线别：{lineCode} (字节数={copyLength})");
            
            // 转换为2个寄存器（3字节需要2个寄存器）
            ushort[] registers = new ushort[2];
            
            // 第1个寄存器：字节0和字节1
            registers[0] = (ushort)((actualBytes[1] << 8) | actualBytes[0]);
            
            // 第2个寄存器：字节2（高字节为0）
            registers[1] = actualBytes[2];
            
            Logger.Debug($"FID线别寄存器值: [0]={registers[0]:X4}, [1]={registers[1]:X4}");
            
            var result = _fidClient!.Write("X=3;10", registers);
            if (result.IsSuccess)
            {
                Logger.Info($"FID线别写入成功：{lineCode}");
                return true;
            }
            
            Logger.Warn($"FID线别写入失败：{result.Message}");
            return false;
        }
        catch (Exception ex)
        {
            Logger.Error(ex, "写入FID线别异常");
            return false;
        }
    }
    
    /// <summary>
    /// 写入完整数据到FID（档位号、数量、流水ID、线别）
    /// </summary>
    public bool WriteFidCompleteData(byte gearNumber, byte quantity, string deviceId, string lineCode)
    {
        try
        {
            Logger.Info($"开始写入FID完整数据：档位号={gearNumber}, 数量={quantity}, 设备ID={deviceId}, 线别={lineCode}");
            
            // 参数验证
            if (string.IsNullOrEmpty(deviceId))
            {
                Logger.Warn("设备ID不能为空");
                return false;
            }
            
            if (string.IsNullOrEmpty(lineCode))
            {
                Logger.Warn("线别不能为空");
                return false;
            }
            
            // 1. 写入档位号和数量
            if (!WriteFidGearAndQuantity(gearNumber, quantity))
            {
                Logger.Error("写入档位号和数量失败");
                return false;
            }
            
            // 2. 写入流水ID（确保10字节）
            var flowIdStr = deviceId.Length > 10 ? deviceId.Substring(0, 10) : deviceId.PadRight(10, '\0');
            var flowIdBytes = Encoding.ASCII.GetBytes(flowIdStr);
            
            if (flowIdBytes.Length != 10)
            {
                Logger.Error($"流水ID字节长度错误: {flowIdBytes.Length}");
                return false;
            }
            
            if (!WriteFidFlowId(flowIdBytes))
            {
                Logger.Error("写入流水ID失败");
                return false;
            }
            
            // 3. 写入线别（与老程序保持一致：PadRight(2, '\0')，但不截断）
            // 老程序：lineBytes = Encoding.ASCII.GetBytes(y.PadRight(2, '\0'));
            var linePadded = lineCode.PadRight(2, '\0');
            var lineBytes = Encoding.ASCII.GetBytes(linePadded);
            
            Logger.Debug($"线别字符串: 原始=\"{lineCode}\", 填充后=\"{linePadded}\", 字节数={lineBytes.Length}");
            Logger.Debug($"线别字节: [{BitConverter.ToString(lineBytes).Replace("-", " ")}]");
            
            if (!WriteFidLineCode(lineBytes))
            {
                Logger.Error("写入线别失败");
                return false;
            }
            
            Logger.Info("FID完整数据写入成功");
            return true;
        }
        catch (Exception ex)
        {
            Logger.Error(ex, "写入FID完整数据异常");
            return false;
        }
    }
    
    #endregion
}
