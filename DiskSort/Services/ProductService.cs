using System.Linq.Expressions;
using DiskSortMachine.APP.Models;
using INET.Tools;
using SqlSugar;
using ZC;
using ZC.IOC;

namespace DiskSortMachine.APP.Services;

public class ProductService
{
	private readonly ISqlSugarClient _dbClient;

	private readonly AppLogger _logger;
	public ProductService(ISqlSugarClient dbClient,
		[Inject(Name = "ProductService")]AppLogger logger
	)
	{
		_logger = logger;
		_dbClient = dbClient;
	}

	public async ValueTask<Result> SaveRecordAsync<T>(T data) where T : class,IDbModel ,new()
	{
		try
		{
			//record.ID = 1;
			int executeCommandAsync = await _dbClient.Insertable(data).ExecuteCommandAsync();
			return Result.OK;
		}
		catch (Exception e)
		{
			_logger.Error($"保存数据异常:{e.Message},异常堆栈{e.StackTrace}");
			return Result.Err($"保存数据异常:{e.Message}");
		}
	}
	
	public async ValueTask<List<T>> GetRecordsAsync<T>(Expression<Func<T, bool>> predicate)where T:class,IDbModel,new()
	{
		return await _dbClient.Queryable<T>()
			.Where(predicate)
			.ToListAsync();
	}

}