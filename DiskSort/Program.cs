using System.Diagnostics;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using AppZC.MgnDu.Core.Devices;
using AppZC.MgnDu.Core.Extensions;
using AppZC.MgnDu.Core.Models.Cfg;
using AppZC.MgnDu.Core.Services;
using Avalonia;
using Avalonia.Controls;
using DiskSortMachine.APP;
using DiskSortMachine.APP.BartenderPrint;
using DiskSortMachine.APP.Config;
using DiskSortMachine.APP.Extensions;
using DiskSortMachine.APP.HttpDemo;
using DiskSortMachine.APP.Models;
using DiskSortMachine.APP.Serives;
using DiskSortMachine.APP.Serives.Base;
using DiskSortMachine.APP.Serives.MianService;
using DiskSortMachine.APP.Serives.MianService.Base;
using DiskSortMachine.APP.Tools;
using DiskSortMachine.APP.UIInterface;
using DiskSortMachine.APP.ViewModels;
using DiskSortMachine.APP.Views;
using DiskSortMachine.APP.Views.AA_Main;
using DiskSortMachine.APP.Views.Curves;
using DiskSortMachine.APP.Views.Curves.CustomCtrl;
using DiskSortMachine.APP.Views.Curves.logger;
using DiskSortMachine.APP.Views.Query;
using DiskSortMachine.APP.Views.SystemConfig;
using DiskSortMachine.APP.Views.UserCtrl;
using RestSharp;
using ZC;
using ZC.IOC;
using ZC.Utils.System;
using AlarmRecordViewModel = DiskSortMachine.APP.Views.Query.AlarmRecordViewModel;
using App = DiskSortMachine.APP.App;
using AppCore = DiskSortMachine.APP.AppCore;
using AutoTestView = DiskSortMachine.APP.Views.AA_Main.Old.AutoTestView;
using AutoTestViewModel = DiskSortMachine.APP.Views.AA_Main.AutoTestViewModel;
using Global = DiskSortMachine.APP.Global;
using PlcSignalViewModel = DiskSortMachine.APP.Views.PLCIO.PlcSignalViewModel;
using ProductConfigViewModel = DiskSortMachine.APP.Views.Printer.ProductConfigViewModel;
using SortMainViewModel = DiskSortMachine.APP.Views.AA_Main.SortMainViewModel;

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
string mutexName = Assembly.GetEntryAssembly()?.GetName().Name ?? "DiskSortMachine.APP";
 _mutex = new Mutex(true, mutexName, out bool isNewInstance);

if (!isNewInstance)
{
	// 已有实例存在，尝试激活它
	ActivateExistingWindow();
	Environment.Exit(0);
	return;
}

var appConfig = new AppConfig()
{
	PlcAddress = "192.168.1.3",
	PlcPort = 502,
	StationNum = 1,
	PlcCycleTime = 200,
	CodeScanner = new SerialPortCodeScannerConfig("COM4", 9600),
	MarkPrinter = new KeyenceMarkPrinterConfig("192.168.250.25", 50002)
};
var app = App.Core = new AppCore();
app.IOC.AddSingleton(app).AddSingleton(appConfig).AddAliasMap<AppConfig, IAppConfigBase>();
var filePath = $"{Environment.CurrentDirectory}/Assets/Configs/NLog.config";

app.UseLogger("Assets/Configs/NLog.config");

var logger = app.GetLogger("App");
logger.Info("Starting app");

SystemConfigModel systemConfigModel = SystemConfigManager.Load();
Global.CurSystemConfig = systemConfigModel;
appConfig.PlcAddress=Global.CurSystemConfig.PlcIp;
appConfig.PlcPort=Global.CurSystemConfig.PlcPort;

#region Internal
AddView<SplashWindow, SplashWindowViewModel>();
AddView<MainWindow, MainWindowViewModel>();
#endregion

#region 主界面显示
//AddView<AutoTestView,AutoTestViewModel>();
AddView<SortMainView, SortMainViewModel>();
AddView<SystemConfigPage, SystemConfigViewModel>();

AddView<DiskWorkRecordQueryPage, DiskWorkRecordViewModel>();

AddView<DataRecordQueryPage, DataRecordViewModel>();
#endregion
AddView<PnQueryPage, PnViewModel>();
AddView<PnAddDialog, PnAddViewModel>();
AddView<LogCtrl, LogViewModel>();
AddView<UserLogCtrl, UserLogViewModel>();
//AddView<MesModeView, MesModeViewModel>();

// 统一模式视图注册
AddView<UnifiedModeView, UnifiedModeViewModel>();
AddView<SharedControlPanel, ViewModelBase>();
AddView<ManualModeContent, AutoTestViewModel>();
AddView<MesModeContent, MesModeViewModel>();

AddView<ScanInputCtrl,ScanInputViewModel>();
AddViewSpecial<ScanInputCtrl,ScanInputViewModel>("工号输入");
AddViewSpecial<ScanInputCtrl,ScanInputViewModel>("母盘输入");
AddViewSpecial<ScanInputCtrl,ScanInputViewModel>("母盘确认");

AddView<AlarmRecordQueryPage,AlarmRecordViewModel>();
AddView<ProductConfigView,ProductConfigViewModel>();
AddView<InputSelectorControl,InputSelectorViewModel>();
AddView<DiskSortReportPage, DiskSortReportViewModel>();

AddView<IODataPage,PlcSignalViewModel>();
app.IOC.AddSingleton<AppService>();

app.IOC.AddSingleton<IAutoTestUiUpdater, AutoTestViewModel>();
app.IOC.AddSingleton<YieldViewModel>();
app.IOC.AddSingleton<DeviceStateViewModel>();
app.IOC.AddSingleton<ModelSelectorViewModel>();

app.IOC.AddSingleton<FormulaService<Formula>>();

app.IOC.AddSingleton<MesMaterialSplitService>();
app.IOC.AddSingleton<SortDeviceService>();
app.IOC.AddSingleton<AlarmService>();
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

app.IOC.AddSingleton<PrinterApp>(specialName:"子盘打印机");

app.IOC.AddSingleton<PrinterApp>(specialName:"母盘打印机");
//app.IOC.AddSingleton<PrinterApp>();

app.IOC.AddSingleton<SubPrintService>();
app.IOC.AddSingleton<MasterPrintService>();
app.IOC.AddSingleton<AutoTestUiProxy>(creator: (ioc) =>
	{
		var viewModel =ioc.Get<AutoTestViewModel>();
		return viewModel.UiProxy;
	});
	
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
	SubPrintService subPrintService = app.IOC.Get<SubPrintService>();
	subPrintService?.Dispose();
	
	MasterPrintService printService = app.IOC.Get<MasterPrintService>();
	printService?.Dispose();
	
	logger.Debug("程序退出....");			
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
	private static string mainWindowTitle = "分盘机自动化系统";
	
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