using SqlSugar;
using ZC.App;
using ZC.IOC;

namespace AppZC.MgnDu.Core.Extensions;

public static class SqliteDatabaseExtensions
{
	public static TApp UseSqliteDataBase<TApp>(this TApp app,
		Action<SqliteDatabaseOptions>? options = null)
		where TApp : Application<TApp>
	{
		var config = new SqliteDatabaseOptions();
		options?.Invoke(config);
		app.IOC.Add<ISqlSugarClient>(config.LifeTimeType, config.SpecialName, oc =>
		{
			var dbConfig = new ConnectionConfig()
			{
				ConnectionString = config.ConnectionString,
			};
			var dbClient = new SqlSugarClient(dbConfig);
			return dbClient;
		});
		return app;
	}
}

public class SqliteDatabaseOptions
{
	public LifetimeType LifeTimeType { get; set; } = LifetimeType.Transient;
	public string? SpecialName { get; set; }
	public string ConnectionString { get; set; } = null!;
}