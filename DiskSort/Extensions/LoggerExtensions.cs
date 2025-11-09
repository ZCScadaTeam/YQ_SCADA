using DiskSortMachine.APP.Views.Curves.CustomCtrl;
using INET.Tools;
using NLog;
using NLog.Config;
using ZC.App;
using ZC.IOC;

namespace DiskSortMachine.APP.Extensions;

public static class LoggerExtensions
{
	public static TApp UseLogger<TApp>(this TApp app, string configPath )
		where TApp : Application<TApp>
	{
		app.IOC.AddSingleton<LogFactory>(creator: oc =>
		{
			var loggerFactory = new LogFactory<AppLogger>();
			
			// 加载配置文件（优先）
			if (!File.Exists(configPath))
				throw new FileNotFoundException("日志配置文件不存在", configPath);

			var config = new XmlLoggingConfiguration(configPath);

			// 检查是否已包含 ViewModelTarget，如果没有则添加
			if (!config.AllTargets.OfType<ViewModelTarget>().Any())
			{
				var viewModelTarget = new ViewModelTarget
				{
					Name = "viewModel",
					Layout = "${longdate} ${level:uppercase=true} ${message}"
				};

				config.AddTarget(viewModelTarget.Name, viewModelTarget);
				config.LoggingRules.Add(new LoggingRule("*", LogLevel.Info, viewModelTarget));
			}

			LogManager.Configuration = config;
			
			loggerFactory.Setup().LoadConfigurationFromFile(configPath);
			return loggerFactory;
		});
		app.IOC.AddTransient<AppLogger>(creator: oc =>
			{
				var ctx = oc.GetContext();
				if (false == ctx.TryGetArgument<string>(out var name, "Name"))
					name="default";
					//throw new ArgumentNullException("Name", "找不到日志记录器名称!");
				return oc.Get<LogFactory>().GetLogger<AppLogger>(name);
			})
			.AddAliasMap<AppLogger, ILogger>()
			.AddAliasMap<AppLogger, ZC.ILogger>()
			.AddAliasMap<AppLogger, Logger>();
		return app;
	}
}