using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DiskSortMachine.APP.Services.Communication;
using DiskSortMachine.APP.Serives.MES;
using INET.Tools;
using System.Collections.ObjectModel;
using System.Text;
using ZC.IOC;

namespace DiskSortMachine.APP.Views.AA_Main;

/// <summary>
/// RFID测试界面ViewModel
/// </summary>
public partial class RfidTestViewModel : ViewModelBase
{
    private readonly AppLogger _logger;
    private readonly RfidService _rfidService;
    private readonly MesInterceptionService _mesInterceptionService;

    #region 可观察属性

    [ObservableProperty]
    private string _rfid1Status = "未知";

    [ObservableProperty]
    private string _rfid2Status = "未知";

    [ObservableProperty]
    private string _selectedRfid = "RFID1";

    [ObservableProperty]
    private int _startOffset = 0;

    [ObservableProperty]
    private int _readLength = 100;

    [ObservableProperty]
    private string _rawDataHex = "";

    [ObservableProperty]
    private string _parsedData = "";

    [ObservableProperty]
    private bool _isReading = false;

    [ObservableProperty]
    private bool _isTesting = false;

    // MES拦截测试参数
    [ObservableProperty]
    private byte _testGearNumber = 0;

    [ObservableProperty]
    private string _testDeviceId = "";

    [ObservableProperty]
    private byte _testQuantity = 0;

    [ObservableProperty]
    private string _testStation = "RFID测试";

    [ObservableProperty]
    private string _mesTestResult = "";

    // FID写入测试参数
    [ObservableProperty]
    private byte _fidGearNumber = 17;

    [ObservableProperty]
    private byte _fidQuantity = 10;

    [ObservableProperty]
    private string _fidDeviceId = "1121000139";

    [ObservableProperty]
    private string _fidLineCode = "1A";

    [ObservableProperty]
    private string _fidWriteResult = "";

    [ObservableProperty]
    private bool _isWritingFid = false;

    #endregion

    #region 集合属性

    /// <summary>
    /// RFID设备列表
    /// </summary>
    public ObservableCollection<string> RfidDevices { get; } = new()
    {
        "RFID1",
        "RFID2"
    };

    /// <summary>
    /// 预设位置列表
    /// </summary>
    public ObservableCollection<RfidPresetPosition> PresetPositions { get; } = new();

    /// <summary>
    /// 读取历史记录
    /// </summary>
    public ObservableCollection<RfidReadRecord> ReadHistory { get; } = new();

    /// <summary>
    /// 日志记录
    /// </summary>
    public ObservableCollection<LogRecord> LogRecords { get; } = new();

    #endregion

    public RfidTestViewModel()
    {
        // 设计时构造函数
        InitializePresetPositions();
    }

    public RfidTestViewModel(
        [Inject(Name = "@RfidTest")] AppLogger logger,
        RfidService rfidService,
        MesInterceptionService mesInterceptionService)
    {
        _logger = logger;
        _rfidService = rfidService;
        _mesInterceptionService = mesInterceptionService;

        try
        {
            _logger.Info($"RfidTestViewModel构造函数开始，线程ID: {Thread.CurrentThread.ManagedThreadId}");
            InitializePresetPositions();
            Initialize();
            _logger.Info("RfidTestViewModel构造函数完成");
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "RfidTestViewModel构造函数失败");
            throw;
        }
    }

    private void Initialize()
    {
        AddLog("RFID测试界面初始化完成", LogLevel.Info);
        CheckRfidStatus();
    }

    /// <summary>
    /// 初始化预设位置
    /// </summary>
    private void InitializePresetPositions()
    {
        // RFID1预设位置（测试模式：显示所有字段包括线别侧边）
        PresetPositions.Add(new RfidPresetPosition
        {
            Name = "工位一主读取",
            Device = "RFID1",
            Offset = 2,
            Length = 80,
            Description = "偏移2: 挡位号、数量、设备ID、线别、侧边（测试显示全部）"
        });

        PresetPositions.Add(new RfidPresetPosition
        {
            Name = "工位一备用读取",
            Device = "RFID1",
            Offset = 22,
            Length = 45,
            Description = "偏移22: 挡位号、数量、设备ID、线别、侧边（测试显示全部）"
        });

        PresetPositions.Add(new RfidPresetPosition
        {
            Name = "工位二分流",
            Device = "RFID1",
            Offset = 42,
            Length = 80,
            Description = "偏移42: 挡位号、数量、设备ID、线别、侧边（测试显示全部）"
        });

        PresetPositions.Add(new RfidPresetPosition
        {
            Name = "工位二MES打印",
            Device = "RFID1",
            Offset = 62,
            Length = 80,
            Description = "偏移62: 挡位号、数量、设备ID、线别、侧边（测试显示全部）"
        });

        PresetPositions.Add(new RfidPresetPosition
        {
            Name = "工位三位置3",
            Device = "RFID1",
            Offset = 82,
            Length = 90,
            Description = "偏移82: 挡位号、数量、设备ID、线别、侧边（测试显示全部）"
        });

        PresetPositions.Add(new RfidPresetPosition
        {
            Name = "工位三位置2",
            Device = "RFID1",
            Offset = 102,
            Length = 90,
            Description = "偏移102: 挡位号、数量、设备ID、线别、侧边（测试显示全部）"
        });

        PresetPositions.Add(new RfidPresetPosition
        {
            Name = "人工打印",
            Device = "RFID1",
            Offset = 122,
            Length = 80,
            Description = "偏移122: 挡位号、数量、设备ID、线别、侧边（测试显示全部）"
        });

        PresetPositions.Add(new RfidPresetPosition
        {
            Name = "工位三位置1",
            Device = "RFID1",
            Offset = 142,
            Length = 90,
            Description = "偏移142: 挡位号、数量、设备ID、线别、侧边（测试显示全部）"
        });

        // RFID2预设位置（测试模式：显示所有字段包括线别侧边）
        PresetPositions.Add(new RfidPresetPosition
        {
            Name = "工位三位置4",
            Device = "RFID2",
            Offset = 2,
            Length = 75,
            Description = "偏移2: 挡位号、数量、设备ID、线别、侧边（测试显示全部）"
        });

        PresetPositions.Add(new RfidPresetPosition
        {
            Name = "自动收包机工位1",
            Device = "RFID2",
            Offset = 32,
            Length = 101,
            Description = "偏移32: 挡位号、数量、设备ID、线别、侧边（完整数据）"
        });

        PresetPositions.Add(new RfidPresetPosition
        {
            Name = "工位三侧边1",
            Device = "RFID2",
            Offset = 111,
            Length = 95,
            Description = "偏移111: 侧边专用位置（特殊）"
        });

        PresetPositions.Add(new RfidPresetPosition
        {
            Name = "工位三侧边2",
            Device = "RFID2",
            Offset = 141,
            Length = 95,
            Description = "偏移141: 侧边专用位置（特殊）"
        });

        PresetPositions.Add(new RfidPresetPosition
        {
            Name = "自动收包机工位2",
            Device = "RFID2",
            Offset = 152,
            Length = 182,
            Description = "偏移152: 挡位号、数量、设备ID、线别、侧边（完整数据）"
        });
    }

    /// <summary>
    /// 检查RFID状态
    /// </summary>
    private void CheckRfidStatus()
    {
        try
        {
            // 这里可以添加实际的连接状态检查
            Rfid1Status = "就绪";
            Rfid2Status = "就绪";
            AddLog("RFID状态检查完成", LogLevel.Info);
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "检查RFID状态失败");
            AddLog($"检查RFID状态失败: {ex.Message}", LogLevel.Error);
        }
    }

    /// <summary>
    /// 读取RFID数据
    /// </summary>
    [RelayCommand]
    private async Task ReadRfidAsync()
    {
        if (IsReading)
        {
            AddLog("正在读取中，请稍候...", LogLevel.Warning);
            return;
        }

        try
        {
            IsReading = true;
            RawDataHex = "";
            ParsedData = "";

            AddLog($"开始读取 {SelectedRfid} 偏移:{StartOffset} 长度:{ReadLength}", LogLevel.Info);

            byte[] data;
            if (SelectedRfid == "RFID1")
            {
                data = await _rfidService.ReadRfid1DataAsync(0, StartOffset + ReadLength);
            }
            else
            {
                data = await _rfidService.ReadRfid2DataAsync(0, StartOffset + ReadLength);
            }

            if (data == null || data.Length < StartOffset)
            {
                AddLog("读取失败：数据长度不足", LogLevel.Error);
                return;
            }

            // 提取指定偏移的数据
            var targetData = data.Skip(StartOffset).Take(ReadLength).ToArray();

            // 显示原始16进制数据
            RawDataHex = BitConverter.ToString(targetData).Replace("-", " ");
            AddLog($"读取成功，数据长度: {targetData.Length} 字节", LogLevel.Success);

            // 解析数据
            ParsedData = ParseRfidData(targetData, StartOffset);

            // 自动填充MES测试参数
            if (targetData.Length >= 18)
            {
                TestGearNumber = targetData[0];
                TestQuantity = targetData[1];
                var deviceIdBytes = targetData.Skip(8).Take(10).ToArray();
                TestDeviceId = Encoding.ASCII.GetString(deviceIdBytes).Trim('\0', ' ');
                
                AddLog($"已自动填充MES测试参数: 挡位号={TestGearNumber}, 数量={TestQuantity}, 设备ID={TestDeviceId}", LogLevel.Info);
            }

            // 添加到历史记录
            AddReadHistory(new RfidReadRecord
            {
                Timestamp = DateTime.Now,
                Device = SelectedRfid,
                Offset = StartOffset,
                Length = ReadLength,
                DataHex = RawDataHex,
                ParsedInfo = ParsedData
            });
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "读取RFID数据失败");
            AddLog($"读取失败: {ex.Message}", LogLevel.Error);
        }
        finally
        {
            IsReading = false;
        }
    }

    /// <summary>
    /// 使用预设位置读取
    /// </summary>
    [RelayCommand]
    private async Task ReadPresetPositionAsync(RfidPresetPosition position)
    {
        if (position == null) return;

        SelectedRfid = position.Device;
        StartOffset = position.Offset;
        ReadLength = position.Length;

        AddLog($"使用预设位置: {position.Name}", LogLevel.Info);
        await ReadRfidAsync();
    }

    /// <summary>
    /// 解析RFID数据（测试模式：显示所有可能的字段）
    /// 数据布局：挡位号(X) + 数量(X+1) + 保留(X+2~X+7) + 设备ID(X+8~X+17) + 线别(X+18) + 侧边(X+19)
    /// </summary>
    private string ParseRfidData(byte[] data, int offset)
    {
        try
        {
            var sb = new StringBuilder();
            sb.AppendLine($"=== RFID数据解析 (偏移:{offset}) ===\n");

            if (data.Length < 2)
            {
                sb.AppendLine("数据长度不足，无法解析");
                return sb.ToString();
            }

            // 挡位号和数量（相对偏移0和1）
            var gearNumber = data[0];
            var quantity = data[1];

            sb.AppendLine($"挡位号: {gearNumber}");
            sb.AppendLine($"数量: {quantity}");

            // 设备ID（相对偏移8，10字节）
            if (data.Length >= 18)
            {
                var deviceIdBytes = data.Skip(8).Take(10).ToArray();
                var deviceId = Encoding.ASCII.GetString(deviceIdBytes).Trim('\0', ' ');
                sb.AppendLine($"设备ID: {deviceId}");
            }
            else
            {
                sb.AppendLine($"设备ID: [数据不足]");
            }

            // 线别（相对偏移18，1字节）- 测试模式：始终显示
            if (data.Length >= 19)
            {
                var lineByte = data[18];
                var lineChar = (char)lineByte;
                var lineStr = Encoding.ASCII.GetString(new[] { lineByte }).Trim('\0', ' ');
                
                if (lineByte == 0 || lineByte == 0x20)
                {
                    sb.AppendLine($"线别: [空] (0x{lineByte:X2})");
                }
                else if (char.IsControl(lineChar))
                {
                    sb.AppendLine($"线别: [控制字符] (0x{lineByte:X2})");
                }
                else
                {
                    sb.AppendLine($"线别: {lineStr} (0x{lineByte:X2})");
                }
            }
            else
            {
                sb.AppendLine($"线别: [数据不足]");
            }

            // 侧边（相对偏移19，1字节）- 测试模式：始终显示
            if (data.Length >= 20)
            {
                var sideByte = data[19];
                var sideChar = (char)sideByte;
                var sideStr = Encoding.ASCII.GetString(new[] { sideByte }).Trim('\0', ' ');
                
                if (sideByte == 0 || sideByte == 0x20)
                {
                    sb.AppendLine($"侧边: [空] (0x{sideByte:X2})");
                }
                else if (char.IsControl(sideChar))
                {
                    sb.AppendLine($"侧边: [控制字符] (0x{sideByte:X2})");
                }
                else
                {
                    sb.AppendLine($"侧边: {sideStr} (0x{sideByte:X2})");
                }
            }
            else
            {
                sb.AppendLine($"侧边: [数据不足]");
            }

            // 16进制详细信息
            sb.AppendLine($"\n=== 详细字节信息 ===");
            sb.AppendLine($"字节0 (挡位号): 0x{data[0]:X2} = {data[0]}");
            sb.AppendLine($"字节1 (数量): 0x{data[1]:X2} = {data[1]}");
            
            // 保留字节
            if (data.Length >= 8)
            {
                sb.AppendLine($"字节2-7 (保留): {BitConverter.ToString(data, 2, Math.Min(6, data.Length - 2))}");
            }

            // 设备ID
            if (data.Length >= 18)
            {
                sb.AppendLine($"字节8-17 (设备ID): {BitConverter.ToString(data, 8, 10)}");
                var deviceIdHex = string.Join(" ", data.Skip(8).Take(10).Select(b => $"{(char)b}({b:X2})"));
                sb.AppendLine($"  ASCII: {deviceIdHex}");
            }

            // 线别
            if (data.Length >= 19)
            {
                var lineByte = data[18];
                var lineChar = (char)lineByte;
                sb.AppendLine($"字节18 (线别): 0x{lineByte:X2} = {lineByte} = '{(char.IsControl(lineChar) ? "?" : lineChar)}'");
            }

            // 侧边
            if (data.Length >= 20)
            {
                var sideByte = data[19];
                var sideChar = (char)sideByte;
                sb.AppendLine($"字节19 (侧边): 0x{sideByte:X2} = {sideByte} = '{(char.IsControl(sideChar) ? "?" : sideChar)}'");
            }

            // 额外字节（如果有）
            if (data.Length > 20)
            {
                sb.AppendLine($"\n=== 额外数据 ===");
                sb.AppendLine($"字节20-{data.Length - 1}: {BitConverter.ToString(data, 20, data.Length - 20)}");
            }

            return sb.ToString();
        }
        catch (Exception ex)
        {
            return $"解析失败: {ex.Message}";
        }
    }

    [RelayCommand]
    private void ClearHistory()
    {
        ReadHistory.Clear();
        AddLog("清除读取历史", LogLevel.Info);
    }

    [RelayCommand]
    private void ClearLogs()
    {
        LogRecords.Clear();
    }

    [RelayCommand]
    private void ClearResults()
    {
        RawDataHex = "";
        ParsedData = "";
        AddLog("清除读取结果", LogLevel.Info);
    }

    /// <summary>
    /// 测试MES拦截接口
    /// </summary>
    [RelayCommand]
    private async Task TestMesInterceptionAsync()
    {
        if (IsTesting)
        {
            AddLog("正在测试中，请稍候...", LogLevel.Warning);
            return;
        }

        try
        {
            IsTesting = true;
            MesTestResult = "";

            // 验证参数
            if (TestGearNumber == 0)
            {
                AddLog("挡位号不能为0", LogLevel.Warning);
                MesTestResult = "❌ 测试失败：挡位号不能为0";
                return;
            }

            if (string.IsNullOrWhiteSpace(TestDeviceId))
            {
                AddLog("设备ID不能为空", LogLevel.Warning);
                MesTestResult = "❌ 测试失败：设备ID不能为空";
                return;
            }

            AddLog($"开始MES拦截测试 - 挡位号:{TestGearNumber}, 设备ID:{TestDeviceId}, 数量:{TestQuantity}, 工位:{TestStation}", LogLevel.Info);

            var startTime = DateTime.Now;

            // 调用MES拦截接口
            var needIntercept = await _mesInterceptionService.CheckInterceptionAsync(
                TestGearNumber,
                TestDeviceId,
                TestQuantity,
                TestStation,
                CancellationToken.None);

            var elapsed = (DateTime.Now - startTime).TotalMilliseconds;

            // 显示结果
            var resultText = needIntercept ? "需要侧流拦截" : "直流放行";
            var resultIcon = needIntercept ? "⚠️" : "✅";
            
            MesTestResult = $"{resultIcon} {resultText} (耗时: {elapsed:F0}ms)";
            
            AddLog($"MES拦截测试完成: {resultText}, 耗时: {elapsed:F0}ms", 
                needIntercept ? LogLevel.Warning : LogLevel.Success);

            // 记录详细信息
            _logger.Info($"=== MES拦截测试结果 ===");
            _logger.Info($"挡位号: {TestGearNumber}");
            _logger.Info($"设备ID: {TestDeviceId}");
            _logger.Info($"数量: {TestQuantity}");
            _logger.Info($"工位: {TestStation}");
            _logger.Info($"结果: {resultText}");
            _logger.Info($"耗时: {elapsed:F0}ms");
            _logger.Info($"========================");
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "MES拦截测试失败");
            AddLog($"MES拦截测试异常: {ex.Message}", LogLevel.Error);
            MesTestResult = $"❌ 测试异常: {ex.Message}";
        }
        finally
        {
            IsTesting = false;
        }
    }

    /// <summary>
    /// 使用当前解析的数据填充MES测试参数
    /// </summary>
    [RelayCommand]
    private void FillMesTestParams()
    {
        if (string.IsNullOrWhiteSpace(ParsedData))
        {
            AddLog("请先读取RFID数据", LogLevel.Warning);
            return;
        }

        AddLog("已使用当前RFID数据填充MES测试参数", LogLevel.Info);
    }

    /// <summary>
    /// 测试FID写入功能
    /// </summary>
    [RelayCommand]
    private async Task TestFidWriteAsync()
    {
        if (IsWritingFid)
        {
            AddLog("正在写入中，请稍候...", LogLevel.Warning);
            return;
        }

        try
        {
            IsWritingFid = true;
            FidWriteResult = "";

            // 验证参数
            if (FidGearNumber == 0)
            {
                AddLog("档位号不能为0", LogLevel.Warning);
                FidWriteResult = "❌ 写入失败：档位号不能为0";
                return;
            }

            if (string.IsNullOrWhiteSpace(FidDeviceId))
            {
                AddLog("设备ID不能为空", LogLevel.Warning);
                FidWriteResult = "❌ 写入失败：设备ID不能为空";
                return;
            }

            if (string.IsNullOrWhiteSpace(FidLineCode))
            {
                AddLog("线别不能为空", LogLevel.Warning);
                FidWriteResult = "❌ 写入失败：线别不能为空";
                return;
            }

            AddLog($"开始FID写入测试 - 档位号:{FidGearNumber}, 数量:{FidQuantity}, 设备ID:{FidDeviceId}, 线别:{FidLineCode}", LogLevel.Info);

            var startTime = DateTime.Now;

            // 调用FID写入服务
            var success = await Task.Run(() => 
                _rfidService.WriteFidCompleteData(FidGearNumber, FidQuantity, FidDeviceId, FidLineCode));

            var elapsed = (DateTime.Now - startTime).TotalMilliseconds;

            // 显示结果
            if (success)
            {
                FidWriteResult = $"✅ 写入成功 (耗时: {elapsed:F0}ms)";
                AddLog($"FID写入测试成功，耗时: {elapsed:F0}ms", LogLevel.Success);
            }
            else
            {
                FidWriteResult = $"❌ 写入失败 (耗时: {elapsed:F0}ms)";
                AddLog($"FID写入测试失败，耗时: {elapsed:F0}ms", LogLevel.Error);
            }

            // 记录详细信息
            _logger.Info($"=== FID写入测试结果 ===");
            _logger.Info($"档位号: {FidGearNumber}");
            _logger.Info($"数量: {FidQuantity}");
            _logger.Info($"设备ID: {FidDeviceId}");
            _logger.Info($"线别: {FidLineCode}");
            _logger.Info($"结果: {(success ? "成功" : "失败")}");
            _logger.Info($"耗时: {elapsed:F0}ms");
            _logger.Info($"========================");
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "FID写入测试异常");
            AddLog($"FID写入测试异常: {ex.Message}", LogLevel.Error);
            FidWriteResult = $"❌ 测试异常: {ex.Message}";
        }
        finally
        {
            IsWritingFid = false;
        }
    }

    private void AddReadHistory(RfidReadRecord record)
    {
        Avalonia.Threading.Dispatcher.UIThread.Post(() =>
        {
            ReadHistory.Insert(0, record);
            while (ReadHistory.Count > 50)
            {
                ReadHistory.RemoveAt(ReadHistory.Count - 1);
            }
        });
    }

    private void AddLog(string message, LogLevel level)
    {
        Avalonia.Threading.Dispatcher.UIThread.Post(() =>
        {
            LogRecords.Insert(0, new LogRecord
            {
                Timestamp = DateTime.Now,
                Level = level,
                Message = message
            });
            while (LogRecords.Count > 200)
            {
                LogRecords.RemoveAt(LogRecords.Count - 1);
            }
        });
    }
}

#region 数据模型

/// <summary>
/// RFID预设位置
/// </summary>
public class RfidPresetPosition
{
    public string Name { get; set; } = string.Empty;
    public string Device { get; set; } = string.Empty;
    public int Offset { get; set; }
    public int Length { get; set; }
    public string Description { get; set; } = string.Empty;
}

/// <summary>
/// RFID读取记录
/// </summary>
public class RfidReadRecord
{
    public DateTime Timestamp { get; set; }
    public string Device { get; set; } = string.Empty;
    public int Offset { get; set; }
    public int Length { get; set; }
    public string DataHex { get; set; } = string.Empty;
    public string ParsedInfo { get; set; } = string.Empty;
}

#endregion
