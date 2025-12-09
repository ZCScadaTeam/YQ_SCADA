/*
using DiskSortMachine.APP.Config;
using DiskSortMachine.APP.Models;
using DiskSortMachine.APP.Serives.Business;
using DiskSortMachine.APP.Serives.MES;
using DiskSortMachine.APP.Services;
using DiskSortMachine.APP.Services.Business;
using DiskSortMachine.APP.Services.Communication;
using DiskSortMachine.APP.Services.MES;
using INET.Tools;
using ZC;
using ZC.IOC;

namespace DiskSortMachine.APP;

/// <summary>
/// 服务注册示例
/// 在Program.cs或AppCore.cs中使用
/// </summary>
public static class ServiceRegistrationExample
{
    /// <summary>
    /// 注册所有服务
    /// </summary>
    public static void RegisterServices(AppCore app, AutoPackageAppConfig config)
    {
        // ========== 配置注册 ==========
        app.IOC.AddSingleton(config);

        /#1#/ ========== 日志注册 ==========
        app.IOC.AddSingleton(new AppLogger("@AutoPLC"));
        app.IOC.AddSingleton(new AppLogger("@WePLC"));
        app.IOC.AddSingleton(new AppLogger("@RFID"));
        app.IOC.AddSingleton(new AppLogger("@Scanner"));
        app.IOC.AddSingleton(new AppLogger("@MES"));
        app.IOC.AddSingleton(new AppLogger("@FlowControl"));
        app.IOC.AddSingleton(new AppLogger("@Station3"));
        app.IOC.AddSingleton(new AppLogger("@PackageProcessing"));#1#

        // ========== 通信服务注册 ==========
        app.IOC.AddSingleton<AutoPlcService>();
        app.IOC.AddSingleton<WePlcService>();
        app.IOC.AddSingleton<RfidService>();
        app.IOC.AddSingleton<ScannerService>();

        // ========== MES服务注册 ==========
        app.IOC.AddSingleton<MesPrintService>();
        app.IOC.AddSingleton<MesInterceptionService>();

        // ========== 业务服务注册 ==========
        app.IOC.AddSingleton<GearMappingService>();
        app.IOC.AddSingleton<PackageProcessingService>();
        app.IOC.AddSingleton<FlowControlService>();
        app.IOC.AddSingleton<Station3Service>();

        // ========== 添加到ServiceManager ==========
      App. Core.ServiceManager!
            // PLC服务
            .AddService(app.IOC.Get<AutoPlcService>())
            .AddService(app.IOC.Get<WePlcService>())
            
            // 通信服务
            .AddService(app.IOC.Get<RfidService>())
            .AddService(app.IOC.Get<ScannerService>())
            
            // 业务服务
          
            .AddService(app.IOC.Get<PackageProcessingService>())
            .AddService(app.IOC.Get<FlowControlService>())
            .AddService(app.IOC.Get<Station3Service>());
    }

    /// <summary>
    /// 完整的Program.cs示例
    /// </summary>
    public static class ProgramExample
    {
        public static void Main(string[] args)
        {
            // 创建应用
            var app = AppCore.CreateBuilder(args)
                .UseAvalonia()
                .Build();

            // 加载配置
            var config = LoadConfiguration();

            // 注册服务
            RegisterServices(app, config);

            // 注册ViewModel和View
            RegisterViewModels(app);

            // 启动应用
            app.Run();
        }

        private static AutoPackageAppConfig LoadConfiguration()
        {
            // 从配置文件加载
            // 实际项目中使用配置系统
            return new AutoPackageAppConfig
            {
                OPName = "自动收包机",
                PlcAddress = "192.168.1.100",
                PlcPort = 102,
                PlcType = "SiemensS7_1200",
                
                AutoPlc = new PlcConnectionConfig
                {
                    Name = "自动收包机PLC",
                    IpAddress = "192.168.1.100",
                    Port = 102,
                    PlcType = "SiemensS7_1200",
                    HeartbeatInterval = 1400
                },
                
                WePlc = new PlcConnectionConfig
                {
                    Name = "WE包装线PLC",
                    IpAddress = "192.168.1.101",
                    Port = 102,
                    PlcType = "SiemensS7_1200",
                    HeartbeatInterval = 1400
                },
                
                Rfid1 = new RfidConnectionConfig
                {
                    Name = "RFID读写器1",
                    IpAddress = "192.168.1.110",
                    Port = 502,
                    SlaveId = 1
                },
                
                Rfid2 = new RfidConnectionConfig
                {
                    Name = "RFID读写器2",
                    IpAddress = "192.168.1.111",
                    Port = 502,
                    SlaveId = 1
                },
                
                Scanner = new ScannerConnectionConfig
                {
                    Name = "德利捷扫码器",
                    IpAddress = "192.168.1.120",
                    Port = 51236,
                    RetryCount = 3
                },
                
                Mes = new MesApiConfig
                {
                    BaseUrl = "http://10.187.40.38:8022/maxwell-mes-wms",
                    Timeout = 30000
                },
                
                Processing = new ProcessingConfig
                {
                    MinProcessInterval = 1000,
                    MaxQueueSize = 120
                }
            };
        }

        private static void RegisterViewModels(AppCore app)
        {
            // 注册ViewModel和View
            // app.AddView<MainView, MainViewModel>();
            // app.AddView<MappingConfigView, MappingConfigViewModel>();
        }
    }

    /// <summary>
    /// 服务事件订阅示例
    /// </summary>
    public static class EventSubscriptionExample
    {
        public static void SubscribeToEvents(AppCore app)
        {
            // 订阅包裹处理事件
            var packageProcessing = app.IOC.Get<PackageProcessingService>();
            packageProcessing.PackageProcessed += OnPackageProcessed;
            packageProcessing.ScanCompleted += OnScanCompleted;

            // 订阅分流控制事件
            var flowControl = app.IOC.Get<FlowControlService>();
            flowControl.FlowCompleted += OnFlowCompleted;

            // 订阅工位三事件
            var station3 = app.IOC.Get<Station3Service>();
            station3.Station3Completed += OnStation3Completed;
        }

        private static void OnPackageProcessed(object? sender, PackageInfo package)
        {
            Console.WriteLine($"包裹处理完成: {package.Barcode}");
        }

        private static void OnScanCompleted(object? sender, ScanResult result)
        {
            Console.WriteLine($"扫码完成: {result.Success}");
        }

        private static void OnFlowCompleted(object? sender, FlowCompletedEventArgs e)
        {
            Console.WriteLine($"分流完成: 工位{e.Station}, 方向{e.Direction}");
        }

        private static void OnStation3Completed(object? sender, Station3CompletedEventArgs e)
        {
            Console.WriteLine($"工位三位置{e.Position}处理完成: 信号{e.ControlSignal}");
        }
    }

    /// <summary>
    /// 服务生命周期管理示例
    /// </summary>
    public static class ServiceLifecycleExample
    {
        public static async Task StartServicesAsync()
        {
            // 启动所有服务
            await Core.ServiceManager!.StartAllAsync();
        }

        public static async Task StopServicesAsync()
        {
            // 停止所有服务
            await Core.ServiceManager!.StopAllAsync();
        }

        public static async Task RestartServiceAsync<T>() where T : class
        {
            var service = Core.IOC.Get<T>();
            if (service is OpStationServiceBase serviceBase)
            {
                await serviceBase.StopAsync();
                await Task.Delay(1000);
                await serviceBase.StartAsync();
            }
        }
    }
}
*/
