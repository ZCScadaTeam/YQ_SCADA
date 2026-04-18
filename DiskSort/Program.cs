using System.Diagnostics;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using AppZC.MgnDu.Core.Devices;
using AppZC.MgnDu.Core.Models.Cfg;
using Avalonia;
using Avalonia.Controls;
using CurveCollect.APP.BartenderPrint;
using CurveCollect.APP.Models;
using CurveCollect.APP.Views;
using CurveCollect.APP.Views.Printer;
using CurveCollect.APP.Serives;
using CurveCollect.APP.Views.Curves.CustomCtrl;
using DiskSortMachine.APP;
using DiskSortMachine.APP.Config;
using DiskSortMachine.APP.Extensions;
using DiskSortMachine.APP.HttpDemo;
using DiskSortMachine.APP.Models;
using DiskSortMachine.APP.Services;
using DiskSortMachine.APP.Services.Business;
using DiskSortMachine.APP.Services.Business.MelsecStations;
using DiskSortMachine.APP.Services.Business.ScrewData;
using DiskSortMachine.APP.Services.Business.ScrewProcess;
using DiskSortMachine.APP.Services.Communication;
using DiskSortMachine.APP.Services.MES;
using DiskSortMachine.APP.Services.MianService;
using DiskSortMachine.APP.Services.MianService.Base;
using DiskSortMachine.APP.Tools;
using DiskSortMachine.APP.UIInterface;
using DiskSortMachine.APP.Views;
using DiskSortMachine.APP.Views.AA_Main;
using DiskSortMachine.APP.Views.Curves;
using DiskSortMachine.APP.Views.Curves.CustomCtrl;
using DiskSortMachine.APP.Views.Curves.logger;
using DiskSortMachine.APP.Views.Query;
using DiskSortMachine.APP.Views.SystemConfig;
using DiskSortMachine.APP.Views.UserCtrl;
using RestSharp;
using Scada.APP.DataCollection.Infrastructure;
using ZC;
using ZC.IOC;
using ZC.Utils.System;
using AlarmRecordViewModel = DiskSortMachine.APP.Views.Query.AlarmRecordViewModel;
using App = DiskSortMachine.APP.App;
using AppCore = DiskSortMachine.APP.AppCore;
using PlcSignalViewModel = DiskSortMachine.APP.Views.PLCIO.PlcSignalViewModel;
using SortMainViewModel = DiskSortMachine.APP.Views.AA_Main.SortMainViewModel;
using FlowLineView = DiskSortMachine.APP.Views.AA_Main.FlowLineView;
using FlowLineViewModel = DiskSortMachine.APP.Views.AA_Main.FlowLineViewModel;
using PackageMachineView = DiskSortMachine.APP.Views.AA_Main.PackageMachineView;
using PackageMachineViewModel = DiskSortMachine.APP.Views.AA_Main.PackageMachineViewModel;
using ScannerView = DiskSortMachine.APP.Views.AA_Main.ScannerView;
using ScannerViewModel = DiskSortMachine.APP.Views.AA_Main.ScannerViewModel;
using GearMappingView = DiskSortMachine.APP.Views.GearMapping.GearMappingView;
using GearMappingViewModel = DiskSortMachine.APP.ViewModels.GearMappingViewModel;
using MesConfig = Scada.APP.DataCollection.Config.MesConfig;

/*ReflectionUtils.CreateStaticVoidMethodDelegate<string[]>(Assembly.Load("INET.CLI").EntryPoint!)
	(args.Concat(["Desktop"]).ToArray());*/
//AllocConsole();
/*ConsoleUtils.DisableQuickEditMode();*/


if (Debugger.IsAttached)
{
	ConsoleUtils.AllocConsole();
	Console.OutputEncoding =Encoding.UTF8;
}
// 程序入口处
string mutexName = Assembly.GetEntryAssembly()?.GetName().Name ?? "Scada.APP";
 _mutex = new Mutex(true, mutexName, out bool isNewInstance);

if (!isNewInstance)
{
	// 已有实例存在，尝试激活它
	ActivateExistingWindow();
	Environment.Exit(0);
	return;
}

// 加载自动收包机配置
// 支持三种方式切换配置：
// 1. 环境变量: set APP_ENVIRONMENT=LocalTest
// 2. 命令行参数: dotnet run -- --local-test
// 3. 直接修改下面的代码

// 方式1: 检查环境变量
var environment = Environment.GetEnvironmentVariable("APP_ENVIRONMENT");

// 方式2: 检查命令行参数
var useLocalTest = args.Contains("--local-test") || args.Contains("-lt");

// 方式3: 手动切换（开发时取消注释下面这行）
 useLocalTest = false;

// 选择配置文件
var configFileName = (environment == "LocalTest" || useLocalTest) 
    ? "AutoPackageConfig.LocalTest.json" 
    : "AutoPackageConfig.json";

var configPath = $"{Environment.CurrentDirectory}/Assets/Configs/{configFileName}";
var autoPackageConfig = ConfigLoader.LoadFromFile(configPath);
AppGlobal.AutoPackageConfigJsonPath = configPath;


var app = App.Core = new AppCore();
app.IOC.AddSingleton(app)
	.AddSingleton(autoPackageConfig)
	.AddAliasMap<AutoPackageAppConfig, AppConfig>()
	.AddAliasMap<AutoPackageAppConfig, IAppConfigBase>()
	.AddAliasMap<AutoPackageAppConfig, OPStationAppConfigBase>();
var filePath = $"{Environment.CurrentDirectory}/Assets/Configs/NLog.config";

app.UseLogger("Assets/Configs/NLog.config");

var logger = app.GetLogger("App");
logger.Info("Starting app");
logger.Info($"配置加载完成: {autoPackageConfig.OPName}");

// 加载系统配置并合并
SystemConfigModel systemConfigModel = SystemConfigManager.Load();
AppGlobal.CurSystemConfig = systemConfigModel;
//ConfigLoader.MergeSystemConfig(autoPackageConfig, systemConfigModel);

#region Internal
AddView<SplashWindow, SplashWindowViewModel>();
AddView<MainWindow, MainWindowViewModel>();
#endregion

#region 主界面显示
//AddView<AutoTestView,AutoTestViewModel>();
AddView<SortMainView, SortMainViewModel>();
AddView<ProductionMonitorView, ProductionMonitorViewModel>();
AddView<PrintConfigView, PrintConfigViewModel>();
AddView<SystemConfigPage, SystemConfigViewModel>();
AddView<DiskSortMachine.APP.Views.Query.AssemblyTraceQueryPage, DiskSortMachine.APP.Views.Query.AssemblyTraceQueryViewModel>();

AddView<DiskWorkRecordQueryPage, DiskWorkRecordViewModel>();

AddView<DataRecordQueryPage, DataRecordViewModel>();
#endregion
AddView<PnQueryPage, PnViewModel>();
AddView<PnAddDialog, PnAddViewModel>();
AddView<LogCtrl, LogViewModel>();
AddView<UserLogCtrl, UserLogViewModel>();
//AddView<MesModeView, MesModeViewModel>();

// 新增：五个Tab的View注册（必须在UnifiedModeViewModel之前注册）
AddView<FlowLineView, FlowLineViewModel>();
AddView<PackageMachineView, PackageMachineViewModel>();
AddView<ScannerView, ScannerViewModel>();
AddView<RfidTestView, RfidTestViewModel>();
AddView<NgRfidView, NgRfidViewModel>();

// 统一模式视图注册
AddView<UnifiedModeView, UnifiedModeViewModel>();
AddView<SharedControlPanel, ViewModelBase>();

AddView<ScanInputCtrl,ScanInputViewModel>();
AddViewSpecial<ScanInputCtrl,ScanInputViewModel>("工号输入");
AddViewSpecial<ScanInputCtrl,ScanInputViewModel>("母盘输入");
AddViewSpecial<ScanInputCtrl,ScanInputViewModel>("母盘确认");

AddView<AlarmRecordQueryPage,AlarmRecordViewModel>();
AddView<InputSelectorControl,InputSelectorViewModel>();
AddView<DiskSortReportPage, DiskSortReportViewModel>();

AddView<IODataPage,PlcSignalViewModel>();

// 档位配置界面
AddView<GearMappingView, GearMappingViewModel>();

// 数据采集平台界面
AddView<DiskSortMachine.APP.Views.DataCollection.RealtimeAlarmView, DiskSortMachine.APP.Views.DataCollection.RealtimeAlarmViewModel>();

app.IOC.AddSingleton<AppService>();

app.IOC.AddSingleton<YieldViewModel>();
app.IOC.AddSingleton<DeviceStateViewModel>();
app.IOC.AddSingleton<ModelSelectorViewModel>();

app.IOC.AddSingleton<FormulaService<Formula>>();

app.IOC.AddSingleton<MesMaterialSplitService>();
app.IOC.AddSingleton<ProductService>();
app.IOC.AddSingleton<MainPlcService>();
app.IOC.AddSingleton<BasePlcIOService, PlcIoService>();

app.IOC.AddSingleton<HttpClientHelper>();
app.IOC.AddSingleton<RestClient>(
	new RestClient(new RestClientOptions()
	{
		Timeout = TimeSpan.FromMilliseconds(10000)
	})
);

app.IOC.AddSingleton<PnDbService>();

// ========== 多语言服务注册 ==========
app.IOC.AddSingleton<DiskSortMachine.APP.Services.Localization.LocalizationService>();
app.IOC.AddSingleton<DiskSortMachine.APP.Services.Localization.LanguageConfigManager>();


#region 自动收包机服务注册

// ========== 通信服务注册 ==========
app.IOC.AddSingleton<DiskSortMachine.APP.Services.Communication.AutoPlcService>();
app.IOC.AddSingleton<DiskSortMachine.APP.Services.Communication.WePlcService>();
app.IOC.AddSingleton<RfidService>(); // 包含RFID1、RFID2和FID功能
app.IOC.AddSingleton<DiskSortMachine.APP.Services.Communication.ScannerService>();

// ========== MES服务注册 ==========
app.IOC.AddSingleton<MesEnvironmentManager>();
app.IOC.AddSingleton<MesPrintService>();
app.IOC.AddSingleton<DiskSortMachine.APP.Serives.MES.MesInterceptionService>();

// ========== 业务服务注册 ==========
app.IOC.AddSingleton<GearMappingService>();
app.IOC.AddSingleton<StatisticsService>(); // 统计数据持久化服务

// PLC心跳服务
app.IOC.AddSingleton<PlcHeartbeatService>();

// WE-包装线PLC服务（对应老程序的WePLC）
app.IOC.AddSingleton<FlowControlService>();
app.IOC.AddSingleton<Station3Service>();
app.IOC.AddSingleton<Station3SideFlowService>();
app.IOC.AddSingleton<Station1BackupService>();
app.IOC.AddSingleton<MesPrintMonitorService>();

// 自动收包机PLC服务（对应老程序的PLC22）
app.IOC.AddSingleton<AutoPlcStation1Service>();
app.IOC.AddSingleton<AutoPlcStation2Service>();
app.IOC.AddSingleton<AutoPlcMesPrintService>();
app.IOC.AddSingleton<AutoPlcNgRequestService>();

#endregion

app.IOC.AddSingleton<ProductAssemblyRecordService>();
app.IOC.AddSingleton<ScrewProcessCoordinator>();

app.IOC.AddSingleton<Op10PlcService>();
app.IOC.AddSingleton<Op20PlcService>();
app.IOC.AddSingleton<Op30PlcService>();
app.IOC.AddSingleton<ScrewDataService>();
app.IOC.AddSingleton<ScrewGunTcpService>();
app.IOC.AddSingleton<PrintService>();

app.IOC.AddSingleton<MarkPrintCodeGenerator>();
app.IOC.AddSingleton<PrinterApp>();
#region 数据采集平台服务注册

// ========== 配置加载器 ==========
app.IOC.AddSingleton<DiskSortMachine.APP.DataCollection.Config.DataCollectionConfigLoader>();

// ========== 配置对象（从配置文件加载） ==========
app.IOC.AddSingleton<DiskSortMachine.APP.DataCollection.Config.DatabaseConfig>(creator: ioc =>
{
    var configLoader = ioc.Get<DiskSortMachine.APP.DataCollection.Config.DataCollectionConfigLoader>();
    var configRoot = configLoader.LoadDatabaseConfig();
    return configRoot.DatabaseConfig;
});

app.IOC.AddSingleton<MesConfig>(creator: ioc =>
{
    var configLoader = ioc.Get<DiskSortMachine.APP.DataCollection.Config.DataCollectionConfigLoader>();
    var configRoot = configLoader.LoadMesConfig();
    return configRoot.MesConfig;
});

app.IOC.AddSingleton<DiskSortMachine.APP.DataCollection.Config.StatusConfig>(creator: ioc =>
{
    var configLoader = ioc.Get<DiskSortMachine.APP.DataCollection.Config.DataCollectionConfigLoader>();
    var configRoot = configLoader.LoadStatusConfig();
    return configRoot.StatusConfig;
});

// ========== 基础设施层服务 ==========
app.IOC.AddSingleton<PlcConnectionPool>();
app.IOC.AddSingleton<DiskSortMachine.APP.DataCollection.Config.AlarmConfigLoader>();
app.IOC.AddSingleton<DiskSortMachine.APP.DataCollection.Services.DatabaseService>();
app.IOC.AddSingleton<DiskSortMachine.APP.DataCollection.Services.StateManager>();
app.IOC.AddSingleton<AddressParserFactory>();


// ========== 数据采集服务 ==========
app.IOC.AddSingleton<DiskSortMachine.APP.DataCollection.Services.MesUploadService>();
app.IOC.AddSingleton<DiskSortMachine.APP.DataCollection.Services.PlcDataCollectionService>();
app.IOC.AddSingleton<DiskSortMachine.APP.DataCollection.Services.AlarmCollectorService>();
app.IOC.AddSingleton<DiskSortMachine.APP.DataCollection.Services.StatusCollectorService>();

#endregion
	
(await app.Initialize()).Unwrap("App初始化失败！");

_ = app.Start().ContinueWith((t) =>
{
	if (t.IsFaulted || t.Result.IsError())
	{
		logger.Error(t.Exception ?? t.Result.Exception, "程序启动失败！发送异常 错误={}", t.Exception?.Message ?? t.Result.Message);
		Environment.Exit(1);
	}
	logger.Info("应用启动成功！");
});
AppDomain.CurrentDomain.UnhandledException += (s, e) =>
{
	logger?.Error(e.ExceptionObject ?? e.ExceptionObject);
};

AppDomain.CurrentDomain.ProcessExit += (sender, args) =>
{
	logger.Debug("程序退出....");
	
	// 保存统计数据
	try
	{
		var statisticsService = app.IOC.Get<StatisticsService>();
		statisticsService?.Stop();
		logger.Info("统计数据已保存");
	}
	catch (Exception ex)
	{
		logger.Error(ex, "保存统计数据失败");
	}
};
App.Create(args);
return;

void AddView<TView, TViewModel>() where TView : Control where TViewModel : ViewModelBase =>
	app.IOC.AddSingleton<TView>(initializer: (oc, view) =>
		{
			view.DataContext = oc.Get<TViewModel>();
			if (view.DataContext is IInjectView injectView)
				injectView.SetView(view);
		})
		.AddSingleton<TViewModel>(initializer: (oc, vm) => vm.SetBindViewKey(
			oc.GetKeyAndRegistrationInfo(typeof(TView), null, out _)));

void AddViewSpecial<TView, TViewModel>(string key) where TView : Control where TViewModel : ViewModelBase =>
	app.IOC.AddSingleton<TView>(initializer: (oc, view) =>
		{
			view.DataContext = oc.GetUseSpecialName<TViewModel>(key);
			if (view.DataContext is IInjectView injectView)
				injectView.SetView(view);
		},specialName:key)
		.AddSingleton<TViewModel>(initializer: (oc, vm) => vm.SetBindViewKey(
			oc.GetKeyAndRegistrationInfo(typeof(TView), key, out _)),specialName:key);

public partial class Program
{
	private static string mainWindowTitle = "数据采集系统";
	
	private static Mutex? _mutex;
	private int a = 1;
	public static AppBuilder BuildAvaloniaApp()
		=> AppBuilder.Configure<App>()
			.UsePlatformDetect()
			.WithInterFont()
			.LogToTrace();
	[DllImport("kernel32.dll")]
	public static extern bool AllocConsole();

	[DllImport("kernel32.dll")]
	public static extern bool FreeConsole();
	
	// Win32 API：查找窗口并激活
	[DllImport("user32.dll")]
	private static extern bool SetForegroundWindow(IntPtr hWnd);

	[DllImport("user32.dll", SetLastError = true)]
	private static extern IntPtr FindWindow(string lpClassName, string lpWindowName);
	
	[DllImport("user32.dll")]
	private static extern bool IsIconic(IntPtr hWnd);

	[DllImport("user32.dll")]
	private static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);

	private const int SW_RESTORE = 9;
	
	private static void ActivateExistingWindow()
	{
		// 根据窗口标题查找已有实例的窗口（标题需与你实际主窗口标题一致）
		string windowTitle = mainWindowTitle;
		IntPtr hWnd = FindWindow(null, windowTitle);

		if (hWnd != IntPtr.Zero)
		{
			// 如果窗口最小化，则还原
			if (IsIconic(hWnd))
			{
				ShowWindow(hWnd, SW_RESTORE);
			}
			SetForegroundWindow(hWnd);
		}
	}
}