/*
using DiskSortMachine.APP.Serives.Base;
using DiskSortMachine.APP.Serives.Base.PlcClients;
using HslCommunication;
using HslCommunication.Core;

namespace DiskSortMachine.APP.Examples;

/// <summary>
/// PLC抽象层使用示例
/// </summary>
public class PlcAbstractionExamples
{
    /// <summary>
    /// 示例1：使用工厂创建不同类型的PLC客户端
    /// </summary>
    public static void Example1_CreatePlcClients()
    {
        // 方式1：使用枚举创建（类型安全）
        var siemensPlc = PlcClientFactory.CreatePlcClient(
            PlcType.SiemensS7_1200,
            "192.168.1.100",
            102);

        // 方式2：使用字符串创建（配置文件友好）
        var modbusPlc = PlcClientFactory.CreatePlcClient(
            "ModbusTcp",
            "192.168.1.101",
            502);

        // 方式3：使用字符串别名
        var omronPlc = PlcClientFactory.CreatePlcClient(
            "Omron",  // 或 "OmronFinsUdp"
            "192.168.1.102",
            9600);
    }

    /// <summary>
    /// 示例2：配置PLC客户端参数
    /// </summary>
    public static void Example2_ConfigurePlcClient()
    {
        var plc = PlcClientFactory.CreatePlcClient(
            PlcType.SiemensS7_1200,
            "192.168.1.100",
            102);

        // 通用配置
        plc.ReceiveTimeOut = 1000;
        //plc.ConnectTimeOut = 3000;
        plc.DataFormat = DataFormat.CDAB;

        // 特定PLC类型的配置
        if (plc is SiemensPlcClient siemens)
        {
            siemens.Rack = 0;
            siemens.Slot = 1;
        }
        else if (plc is ModbusPlcClient modbus)
        {
            modbus.Station = 1;
        }
        else if (plc is OmronPlcClient omron)
        {
            omron.SA1 = 213;
            omron.DA1 = 0;
        }
    }

    /// <summary>
    /// 示例3：连接和基本读写操作
    /// </summary>
    public static async Task Example3_BasicReadWrite()
    {
        var plc = PlcClientFactory.CreatePlcClient(
            PlcType.SiemensS7_1200,
            "192.168.1.100",
            102);

        try
        {
            // 连接PLC
            var connectResult = plc.ConnectServer();
            if (!connectResult.IsSuccess)
            {
                Console.WriteLine($"连接失败: {connectResult.Message}");
                return;
            }

            Console.WriteLine("连接成功！");

            // 读取操作
            var readResult = await plc.ReadAsync("DB1.0", 100);
            if (readResult.IsSuccess)
            {
                Console.WriteLine($"读取成功，数据长度: {readResult.Content.Length}");
            }

            // 读取Int16
            var int16Result = await plc.ReadInt16Async("DB1.0");
            if (int16Result.IsSuccess)
            {
                Console.WriteLine($"读取Int16: {int16Result.Content}");
            }

            // 读取Bool
            var boolResult =  plc.ReadBool("M0.0");
            if (boolResult.IsSuccess)
            {
                Console.WriteLine($"读取Bool: {boolResult.Content}");
            }

            // 写入操作
            var writeResult = await plc.WriteAsync("DB1.100", (short)123);
            if (writeResult.IsSuccess)
            {
                Console.WriteLine("写入成功！");
            }

            // 写入Float
            var floatWriteResult = await plc.WriteAsync("DB1.102", 3.14f);
            if (floatWriteResult.IsSuccess)
            {
                Console.WriteLine("写入Float成功！");
            }

            // 写入Bool
            var boolWriteResult = await plc.WriteAsync("M0.0", true);
            if (boolWriteResult.IsSuccess)
            {
                Console.WriteLine("写入Bool成功！");
            }
        }
        finally
        {
            // 断开连接
            plc.ConnectClose();
            plc.Dispose();
        }
    }

    /// <summary>
    /// 示例4：批量读写操作
    /// </summary>
    public static async Task Example4_BatchReadWrite()
    {
        var plc = PlcClientFactory.CreateClient(
            PlcType.SiemensS7_1200,
            "192.168.1.100",
            102);

        try
        {
            plc.ConnectServer();

            // 批量读取
            var addresses = new[] { "DB1.0", "DB1.10", "DB1.20" };
            foreach (var address in addresses)
            {
                var result = await plc.ReadInt16Async(address);
                if (result.IsSuccess)
                {
                    Console.WriteLine($"{address}: {result.Content}");
                }
            }

            // 写入Float数组
            var floatArray = new[] { 1.1f, 2.2f, 3.3f, 4.4f };
            var writeArrayResult = await plc.WriteAsync("DB1.100", floatArray);
            if (writeArrayResult.IsSuccess)
            {
                Console.WriteLine("写入Float数组成功！");
            }
        }
        finally
        {
            plc.ConnectClose();
            plc.Dispose();
        }
    }

    /// <summary>
    /// 示例5：在自定义服务中使用（推荐方式）
    /// </summary>
    public class MyCustomPlcService : PlcServiceTcpBase
    {
        public MyCustomPlcService(
            AppLogger logger,
            OPStationAppConfigBase appConfig)
            : base(logger, appConfig)
        {
            // Plc客户端已自动创建
            // 类型由配置文件中的PlcType决定
        }

        protected override async Task Main(CancellationTokenSource cts)
        {
            while (!cts.IsCancellationRequested)
            {
                if (!IsConnected)
                {
                    var result = Plc.ConnectServer();
                    IsConnected = result.IsSuccess;
                    if (!IsConnected)
                    {
                        await Task.Delay(5000);
                        continue;
                    }
                }

                // 读取PLC数据
                var readResult = await Plc.ReadAsync("DB1.0", 100);
                if (readResult.IsSuccess)
                {
                    // 处理数据
                    ProcessData(readResult.Content);
                }
                else
                {
                    Logger.Error($"读取失败: {readResult.Message}");
                    IsConnected = false;
                }

                await Task.Delay(100);
            }
        }

        private void ProcessData(byte[] data)
        {
            // 处理数据逻辑
        }
    }

    /// <summary>
    /// 示例6：切换不同PLC类型（通过配置）
    /// </summary>
    public static void Example6_SwitchPlcTypes()
    {
        // 场景1：使用西门子S7-1200
        var config1 = new
        {
            PlcType = "SiemensS7_1200",
            PlcAddress = "192.168.1.100",
            PlcPort = 102
        };

        var plc1 = PlcClientFactory.CreateClient(
            config1.PlcType,
            config1.PlcAddress,
            config1.PlcPort);

        // 场景2：切换到Modbus TCP（只需修改配置）
        var config2 = new
        {
            PlcType = "ModbusTcp",
            PlcAddress = "192.168.1.101",
            PlcPort = 502
        };

        var plc2 = PlcClientFactory.CreateClient(
            config2.PlcType,
            config2.PlcAddress,
            config2.PlcPort);

        // 场景3：切换到欧姆龙（只需修改配置）
        var config3 = new
        {
            PlcType = "OmronFinsUdp",
            PlcAddress = "192.168.1.102",
            PlcPort = 9600
        };

        var plc3 = PlcClientFactory.CreateClient(
            config3.PlcType,
            config3.PlcAddress,
            config3.PlcPort);

        // 所有PLC使用相同的接口，代码无需修改！
    }

    /// <summary>
    /// 示例7：错误处理
    /// </summary>
    public static async Task Example7_ErrorHandling()
    {
        var plc = PlcClientFactory.CreateClient(
            PlcType.SiemensS7_1200,
            "192.168.1.100",
            102);

        try
        {
            // 连接错误处理
            var connectResult = plc.ConnectServer();
            if (!connectResult.IsSuccess)
            {
                Console.WriteLine($"连接失败: {connectResult.ErrorCode} - {connectResult.Message}");
                return;
            }

            // 读取错误处理
            var readResult = await plc.ReadAsync("DB1.0", 100);
            if (!readResult.IsSuccess)
            {
                Console.WriteLine($"读取失败: {readResult.ErrorCode} - {readResult.Message}");
                
                // 检查是否是连接错误
                if (plc.IsSocketError)
                {
                    Console.WriteLine("检测到连接错误，尝试重连...");
                    plc.ConnectClose();
                    connectResult = plc.ConnectServer();
                }
            }

            // 写入错误处理
            var writeResult = await plc.WriteAsync("DB1.100", (short)123);
            if (!writeResult.IsSuccess)
            {
                Console.WriteLine($"写入失败: {writeResult.ErrorCode} - {writeResult.Message}");
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"异常: {ex.Message}");
        }
        finally
        {
            plc.ConnectClose();
            plc.Dispose();
        }
    }

    /// <summary>
    /// 示例8：访问底层HSL客户端（特殊场景）
    /// </summary>
    public static void Example8_AccessNativeClient()
    {
        var plc = PlcClientFactory.CreateClient(
            PlcType.SiemensS7_1200,
            "192.168.1.100",
            102);

        // 如果需要使用HSL特有的方法，可以获取底层客户端
        if (plc is SiemensPlcClient siemensClient)
        {
            var nativeClient = siemensClient.GetNativeClient();
            
            // 使用HSL SiemensS7Net特有的方法
            // 例如：nativeClient.ReadFromCoreServer(...)
        }
    }

    /// <summary>
    /// 示例9：不同PLC的地址格式
    /// </summary>
    public static async Task Example9_AddressFormats()
    {
        // 西门子S7地址格式
        var siemensPlc = PlcClientFactory.CreateClient(PlcType.SiemensS7_1200, "192.168.1.100", 102);
        await siemensPlc.ReadAsync("DB1.0", 10);      // DB块
        await siemensPlc.ReadInt16Async("MW0");       // M区字
        await siemensPlc.ReadBoolAsync("M0.0");       // M区位

        // Modbus地址格式
        var modbusPlc = PlcClientFactory.CreateClient(PlcType.ModbusTcp, "192.168.1.101", 502);
        await modbusPlc.ReadAsync("40000", 10);       // 保持寄存器
        await modbusPlc.ReadAsync("30000", 10);       // 输入寄存器
        await modbusPlc.ReadBoolAsync("0");           // 线圈

        // 欧姆龙地址格式
        var omronPlc = PlcClientFactory.CreateClient(PlcType.OmronFinsUdp, "192.168.1.102", 9600);
        await omronPlc.ReadAsync("D0", 10);           // DM区
        await omronPlc.ReadAsync("CIO0", 10);         // CIO区
        await omronPlc.ReadAsync("W0", 10);           // WR区

        // 三菱地址格式
        var melsecPlc = PlcClientFactory.CreateClient(PlcType.MelsecMc, "192.168.1.103", 6000);
        await melsecPlc.ReadAsync("D0", 10);          // D寄存器
        await melsecPlc.ReadBoolAsync("M0");          // M位
        await melsecPlc.ReadBoolAsync("X0");          // X输入
    }

    /// <summary>
    /// 示例10：配置文件集成
    /// </summary>
    public class ConfigurationExample
    {
        // appsettings.json 示例：
        /*
        {
          "PlcAddress": "192.168.1.100",
          "PlcPort": 102,
          "PlcType": "SiemensS7_1200",
          "StationNum": 1,
          "PlcReceiveTimeout": 1000,
          "PlcCycleTime": 200
        }
        #1#

        public void LoadFromConfiguration()
        {
            // 从配置文件加载
            var config = LoadConfig(); // 假设这是加载配置的方法

            // 创建PLC客户端
            var plc = PlcClientFactory.CreateClient(
                config.PlcType,
                config.PlcAddress,
                config.PlcPort);

            plc.ReceiveTimeOut = config.PlcReceiveTimeout;

            // 根据PLC类型设置特定参数
            if (plc is ModbusPlcClient modbus && config.StationNum > 0)
            {
                modbus.Station = config.StationNum;
            }
        }

        private dynamic LoadConfig()
        {
            // 实际项目中从配置文件加载
            return new
            {
                PlcType = "SiemensS7_1200",
                PlcAddress = "192.168.1.100",
                PlcPort = 102,
                StationNum = 1,
                PlcReceiveTimeout = 1000
            };
        }
    }
}
*/
