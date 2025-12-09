using INET.Tools;
using SqlSugar;
using ZC;
using ZC.IOC;
using ZC.TaskService;

namespace DiskSortMachine.APP.Services;

public class AppService : MainTaskService
{
	private readonly AppLogger _logger;
	private readonly AppCore _appCore;

	public AppService(
		[Inject(Name = "@App")] AppLogger logger,
		AppCore appCore
	) : base(logger.Name)
	{
		_logger = logger;
		_appCore = appCore;
	}

	protected override ValueTask<Result> OnInitialize(object? context = null, CancellationToken ctk = new())
	{
		try
		{
			using var dbClient = _appCore.IOC.Get<ISqlSugarClient>();
			var tableList = dbClient.DbMaintenance.GetTableInfoList(false);
			foreach (var table in tableList)
			{
				Console.WriteLine($"Find Db Table: {table.Name}, Description: {table.Description}");
			}
		}
		catch (Exception e)
		{
			_logger.Error(e, "数据库连接失败！{}", e.Message);
		}

		return base.OnInitialize(context, ctk);
	}

	protected override async Task Main(CancellationTokenSource cts)
	{
		while (cts.IsCancellationRequested == false)
		{
			await Task.Delay(1000, cts.Token);
		}
	}
}