using AppZC.MgnDu.Core.Models;
using AppZC.MgnDu.Core.Models.Cfg;
using AppZC.MgnDu.Core.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using DiskSortMachine.APP.Models;
using DiskSortMachine.APP.Services;
using DiskSortMachine.APP.Services.Business;
using DiskSortMachine.APP.Services.Communication;
using DiskSortMachine.APP.Views.Curves.Model;
using SqlSugar;
using ZC.App;
using ZC.IOC;

namespace DiskSortMachine.APP;

public class AppCore<TApp> : Application<TApp> where TApp : Application<TApp>
{
	public AppCore()
	{
		Events.OnStarted += (app) =>
		{
			var logger = GetLogger("App");
			app.ServiceManager!.OnServiceErrorExitEvent += (e) =>
			{
				logger.Error(e.Error.Exception, "服务发生错误 服务={} 错误={}:{}", e.Service, e.Error.Code, e.Error.Message);
				return Task.CompletedTask;
			};
			
			// 不在这里启动服务，延迟到主窗口加载完成后
			logger.Info("应用启动完成，等待主窗口初始化...");
			return Task.CompletedTask;
		};
		
		Events.OnStart += static (app) =>
		{
			// 添加自动收包机服务到ServiceManager（但不启动）
			// 注意：不要在这里调用AddService，因为框架会自动启动它们
			// 我们将在MainWindow.Opened事件中手动添加和启动服务
			var logger = app.GetLogger("App");
			logger.Info("OnStart事件触发，跳过服务注册（将在MainWindow.Opened中注册）");
			
			return Task.CompletedTask;
		};
		Events.OnDestroyed += (app) =>
		{
			return Task.CompletedTask;
		};
	}
	
	/// <summary>
	/// 启动所有设备服务（在主窗口加载完成后调用）
	/// </summary>
	public void StartDeviceServices()
	{
		var logger = GetLogger("App");
		try
		{
			logger.Info($"主窗口已加载，开始注册并启动设备服务... 线程ID: {Thread.CurrentThread.ManagedThreadId}");
			
			// 先注册服务到ServiceManager
			logger.Debug("正在注册自动收包机服务到ServiceManager...");
			ServiceManager!
				// 通信服务
				.AddService(IOC.Get<DiskSortMachine.APP.Services.Communication.AutoPlcService>())
				.AddService(IOC.Get<DiskSortMachine.APP.Services.Communication.WePlcService>())
				.AddService(IOC.Get<RfidService>())
				.AddService(IOC.Get<DiskSortMachine.APP.Services.Communication.ScannerService>())
				// PLC心跳服务
				.AddService(IOC.Get<PlcHeartbeatService>())
				// WE-包装线PLC业务服务（对应老程序的WePLC）
				.AddService(IOC.Get<FlowControlService>())
				.AddService(IOC.Get<Station3Service>())
				.AddService(IOC.Get<Station3SideFlowService>())
				.AddService(IOC.Get<Station1BackupService>())
				.AddService(IOC.Get<MesPrintMonitorService>())
				// 自动收包机PLC业务服务（对应老程序的PLC22）
				.AddService(IOC.Get<AutoPlcStation1Service>())
				.AddService(IOC.Get<AutoPlcStation2Service>())
				.AddService(IOC.Get<AutoPlcMesPrintService>())
				.AddService(IOC.Get<AutoPlcNgRequestService>())
				// 数据采集平台服务
				.AddService(IOC.Get<DiskSortMachine.APP.DataCollection.Services.PlcDataCollectionService>())
				.AddService(IOC.Get<DiskSortMachine.APP.DataCollection.Services.AlarmCollectorService>())
				.AddService(IOC.Get<DiskSortMachine.APP.DataCollection.Services.StatusCollectorService>())
				.AddService(IOC.Get<DiskSortMachine.APP.DataCollection.Services.MesUploadService>());
			
			logger.Info("自动收包机服务注册完成");
			
			// 然后启动所有服务
			logger.Debug("调用ServiceManager.Start()");
			ServiceManager.Start();
			logger.Info("设备服务启动完成");
			logger.Info("服务列表：WePlc, AutoPlc, RFID1, RFID2, Scanner, PlcHeartbeat, FlowControl, Station3, Station3SideFlow, Station1Backup, MesPrintMonitor, AutoPlcStation1, AutoPlcStation2, AutoPlcMesPrint, AutoPlcNgRequest, PlcDataCollection, AlarmCollector, StatusCollector, MesUpload");
		}
		catch (Exception ex)
		{
			logger.Error(ex, "设备服务启动失败");
			throw;
		}
	}
	
	/// <summary>
	/// 初始化多语言服务
	/// </summary>
	private async Task InitializeLocalizationServiceAsync()
	{
		var logger = GetLogger("App");
		try
		{
			logger.Info("[InitializeLocalizationServiceAsync] 开始初始化多语言服务...");
			
			// 获取LanguageConfigManager和LocalizationService实例
			logger.Info("[InitializeLocalizationServiceAsync] 获取服务实例...");
			var languageConfigManager = IOC.Get<DiskSortMachine.APP.Services.Localization.LanguageConfigManager>();
			var localizationService = IOC.Get<DiskSortMachine.APP.Services.Localization.LocalizationService>();
			logger.Info("[InitializeLocalizationServiceAsync] 服务实例获取成功");
			
			// 清除缓存，确保加载最新的资源文件
			logger.Info("[InitializeLocalizationServiceAsync] 清除资源缓存...");
			localizationService.ClearCache();
			
			// 从配置文件加载用户偏好的语言
			logger.Info("[InitializeLocalizationServiceAsync] 加载用户偏好语言...");
			var preferredLanguage = languageConfigManager.LoadLanguagePreference();
			logger.Info($"[InitializeLocalizationServiceAsync] 用户偏好语言: {preferredLanguage}");
			
			// 切换到用户偏好的语言
			logger.Info("[InitializeLocalizationServiceAsync] 开始切换语言...");
			await localizationService.SwitchLanguageAsync(preferredLanguage);
			logger.Info("[InitializeLocalizationServiceAsync] 语言切换完成");
			
			logger.Info($"[InitializeLocalizationServiceAsync] 多语言服务初始化完成，当前语言: {localizationService.CurrentLanguage}");
		}
		catch (Exception ex)
		{
			logger.Error(ex, "[InitializeLocalizationServiceAsync] 多语言服务初始化失败，将使用默认语言（中文简体）");
			logger.Error($"[InitializeLocalizationServiceAsync] 异常详情: {ex.Message}");
			logger.Error($"[InitializeLocalizationServiceAsync] 堆栈跟踪: {ex.StackTrace}");
			// 不抛出异常，允许应用继续运行
		}
	}

	protected override async Task OnInitialize(object? context = null)
	{
		var appConfig = IOC.Get<IAppConfigBase>();
		IOC.AddTransient<ISqlSugarClient>(creator: ioc =>
		{
			var dbClient = new SqlSugarClient(new ConnectionConfig()
			{
				DbType = appConfig.DbType,
				ConnectionString = appConfig.DbConnectionString,
				IsAutoCloseConnection = true,
			});
			if (appConfig.EnableSqlLog)
				dbClient.Aop.OnLogExecuting = (sql, pars) => { Console.WriteLine($"{DateTime.Now:yyMMdd:HH:mm:ss.fff :}"+sql); };
			OnDatabaseClientCreated(dbClient);
			return dbClient;
		});

		IOC.AddTransient<KeyValueStorage>();
		IOC.AddSingleton<AdminPermissionService>();
		
		// 初始化多语言服务
		await InitializeLocalizationServiceAsync();
		
		return;
	}

	protected virtual void OnDatabaseClientCreated(ISqlSugarClient dbClient)
	{
		dbClient.CodeFirst.InitTables<KeyValueStorageItem>();
		dbClient.CodeFirst.InitTables<SubDiskData>();
		dbClient.CodeFirst.InitTables<MasterDiskData>();
		dbClient.CodeFirst.InitTables<PnData>();
		dbClient.CodeFirst.InitTables<DiskWorkRecord>();
	}
}

[ObservableObject]
public partial class AppCore : AppCore<AppCore>
{
	[ObservableProperty] private string? _dbStatusText = "未连接";
}