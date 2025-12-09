using AppZC.MgnDu.Core.Models;
using AppZC.MgnDu.Core.Models.Cfg;
using AppZC.MgnDu.Core.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using DiskSortMachine.APP.Models;
using DiskSortMachine.APP.Services;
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
			app.ServiceManager.Start();
			return Task.CompletedTask;
		};
		
		Events.OnStart += static (app) =>
		{
			/*app.ServiceManager!
				.AddService(app.IOC.Get<PlcService>())
				//.AddService(app.IOC.Get<io>())
				.AddService(app.IOC.Get<AppService>())
				;*/
			return Task.CompletedTask;
		};
		Events.OnDestroyed += (app) =>
		{
			return Task.CompletedTask;
		};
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