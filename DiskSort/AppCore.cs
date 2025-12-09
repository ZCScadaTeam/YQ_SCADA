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
			try
			{
				var logger = app.GetLogger("App");
				logger.Info("正在注册自动收包机服务到ServiceManager...");
				
				app.ServiceManager!
					// 通信服务
					.AddService(app.IOC.Get<DiskSortMachine.APP.Services.Communication.AutoPlcService>())
					.AddService(app.IOC.Get<DiskSortMachine.APP.Services.Communication.WePlcService>())
					.AddService(app.IOC.Get<RfidService>())
					.AddService(app.IOC.Get<DiskSortMachine.APP.Services.Communication.ScannerService>())
					// 业务服务
					.AddService(app.IOC.Get<PackageProcessingService>())
					.AddService(app.IOC.Get<FlowControlService>())
					.AddService(app.IOC.Get<Station3Service>());
				
				logger.Info("自动收包机服务注册完成（尚未启动）");
			}
			catch (Exception ex)
			{
				var logger = app.GetLogger("App");
				logger.Error(ex, "自动收包机服务注册失败");
			}
			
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
			logger.Info($"主窗口已加载，开始启动设备服务... 线程ID: {Thread.CurrentThread.ManagedThreadId}");
			logger.Debug("调用ServiceManager.Start()之前");
			ServiceManager?.Start();
			logger.Info("设备服务启动完成");
		}
		catch (Exception ex)
		{
			logger.Error(ex, "设备服务启动失败");
			throw;
		}
	}

	protected override Task OnInitialize(object? context = null)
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
		
		return base.OnInitialize(context);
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