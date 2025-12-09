using System.Text.Json;
using AppZC.MgnDu.Core.Models;
using SqlSugar;
using ZC;
using ZC.DataProcess;

namespace AppZC.MgnDu.Core.Services;

public class StorageServiceErrCode
{
	public const int NotFound = -2;
}

public class KeyValueStorage : IRentable<ISqlSugarClient>, IAsyncRentable<ISqlSugarClient>
{
	private readonly ISqlSugarClient _dbClient;
	private readonly Action<ISqlSugarClient> _dbReturnHandler;
	private readonly SemaphoreSlim _lock;

	public void StartTransaction()
	{
		_dbClient.Ado.BeginTran();
	}

	public void RollbackTransaction()
	{
		_dbClient.Ado.RollbackTran();
	}

	public void CommitTransaction()
	{
		_dbClient.Ado.CommitTran();
	}

	public KeyValueStorage(ISqlSugarClient dbClient)
	{
		_dbClient = dbClient;
		_lock = new SemaphoreSlim(1, 1);
		_dbReturnHandler = t => _lock.Release();
	}

	public async ValueTask<RentResult<ISqlSugarClient>> RentAsync(int timeout = -1)
	{
		await _lock.WaitAsync();
		return new RentResult<ISqlSugarClient>(_dbClient, _dbReturnHandler);
	}

	public RentResult<ISqlSugarClient> Rent(int timeout = -1)
	{
		_lock.Wait();
		return new RentResult<ISqlSugarClient>(_dbClient, _dbReturnHandler);
	}

	public Result<KeyValueStorageItem> Get(string name, string groupName = "")
	{
		using var rentDbClientResult = Rent();
		var dbClient = rentDbClientResult.Value;
		try
		{
			var configStorageItem =
				dbClient.Queryable<KeyValueStorageItem>().First(t => t.GroupName == groupName && t.Name == name);
			if (configStorageItem == null)
				return Result.Err<KeyValueStorageItem>(StorageServiceErrCode.NotFound, "配置不存在");
			return Result.Ok(configStorageItem);
		}
		catch (Exception ex)
		{
			return Result.Err<KeyValueStorageItem>(-1, $"获取配置失败发生异常！ {ex.Message}", ex);
		}
	}

	public async ValueTask<Result<KeyValueStorageItem>> GetAsync(string name, string groupName = "")
	{
		using var rentDbClientResult = await RentAsync();
		var dbClient = rentDbClientResult.Value;
		try
		{
			var configStorageItem =
				await dbClient.Queryable<KeyValueStorageItem>().FirstAsync(t => t.GroupName == groupName && t.Name == name);
			if (configStorageItem == null)
				return Result.Err<KeyValueStorageItem>("配置不存在");
			return Result.Ok(configStorageItem);
		}
		catch (Exception ex)
		{
			return Result.Err<KeyValueStorageItem>(-1, $"获取配置失败发生异常！ {ex.Message}", ex);
		}
	}

	public Result<T> GetValueOrDefault<T>(string name, T? defaultValue = default, string groupName = "")
	{
		using var rentDbClientResult = Rent();
		var dbClient = rentDbClientResult.Value;
		try
		{
			var value =
				dbClient.Queryable<KeyValueStorageItem>()
					.Where(t => t.GroupName == groupName && t.Name == name)
					.Select(t => t.Value)
					.First();
			if (value == null)
				return defaultValue!;
			var convertResult = ValueConvertUtils.ToTargetType<T>(value);
			return convertResult;
		}
		catch (Exception ex)
		{
			return Result.Err<T>(-1, $"获取配置失败发生异常！ {ex.Message}", ex);
		}
	}

	public Result<T> GetValue<T>(string name, string groupName = "")
	{
		using var rentDbClientResult = Rent();
		var dbClient = rentDbClientResult.Value;
		try
		{
			var value =
				dbClient.Queryable<KeyValueStorageItem>()
					.Where(t => t.GroupName == groupName && t.Name == name)
					.Select(t => t.Value)
					.First();
			if (value == null)
				return Result.Err<T>(-2, "配置不存在或者为空");
			var convertResult = ValueConvertUtils.ToTargetType<T>(value);
			return convertResult;
		}
		catch (Exception ex)
		{
			return Result.Err<T>(-1, $"获取配置失败发生异常！ {ex.Message}", ex);
		}
	}

	public async ValueTask<Result<T>> GetValueAsync<T>(string name, string groupName = "")
	{
		using var rentDbClientResult = await RentAsync();
		var dbClient = rentDbClientResult.Value;
		try
		{
			var value =
				await dbClient.Queryable<KeyValueStorageItem>()
					.Where(t => t.GroupName == groupName && t.Name == name)
					.Select(t => t.Value)
					.FirstAsync();
			if (value == null)
				return Result.Err<T>("配置不存在或者为空");
			var convertResult = ValueConvertUtils.ToTargetType<T>(value);
			return convertResult;
		}
		catch (Exception ex)
		{
			return Result.Err<T>(-1, $"获取配置失败发生异常！ {ex.Message}", ex);
		}
	}

	public Result Set<T>(string name, T value, string? comment = null, string groupName = "")
	{
		using var rentDbClientResult = Rent();
		var dbClient = rentDbClientResult.Value;
		var writeValue = value as string;
		if (writeValue == null)
		{
			if (typeof(T).IsValueType)
				writeValue = value!.ToString();
			else if (value == null)
				writeValue = null;
			else
				try
				{
					writeValue = JsonSerializer.Serialize(value, Global.JsonOptions.Default);
				}
				catch (Exception ex)
				{
					return Result.Err(-1, "写入失败，值序列化失败！", ex);
				}
		}

		try
		{
			int changedRowCount;
			if (false == dbClient.Queryable<KeyValueStorageItem>().Any(t => t.GroupName == groupName && t.Name == name))
				changedRowCount = dbClient.Insertable(new KeyValueStorageItem
				{
					GroupName = groupName,
					Name = name,
					Value = writeValue,
					Comment = string.Empty,
					UpdateTime = DateTime.Now
				}).ExecuteCommand();
			else
				changedRowCount = dbClient.Updateable<KeyValueStorageItem>()
					.SetColumns(nameof(KeyValueStorageItem.Value), writeValue)
					.SetColumns(nameof(KeyValueStorageItem.Comment), comment)
					.SetColumns(nameof(KeyValueStorageItem.UpdateTime), DateTime.Now)
					.Where(t => t.GroupName == groupName && t.Name == name)
					.ExecuteCommand();

			if (changedRowCount <= 0)
				return Result.Err("修改失败 受影响行数为0");
			return Result.OK;
		}
		catch (Exception ex)
		{
			return Result.Err(-1, $"配置更新失败，发生异常! {ex.Message}", ex);
		}
	}

	public async ValueTask<Result> SetAsync<T>(string name, T value, string? comment = null, string groupName = "")
	{
		using var rentDbClientResult = await RentAsync();
		var dbClient = rentDbClientResult.Value;
		var writeValue = value as string;
		if (writeValue == null)
		{
			if (typeof(T).IsValueType)
				writeValue = value!.ToString();
			else if (value == null)
				writeValue = null;
			else
				try
				{
					writeValue = JsonSerializer.Serialize(value, Global.JsonOptions.Default);
				}
				catch (Exception ex)
				{
					return Result.Err(-1, "写入失败，值序列化失败！", ex);
				}
		}

		try
		{
			int changedRowCount;
			if (false == dbClient.Queryable<KeyValueStorageItem>().Any(t => t.GroupName == groupName && t.Name == name))
				changedRowCount = await dbClient.Insertable(new KeyValueStorageItem
				{
					GroupName = groupName,
					Name = name,
					Value = writeValue,
					Comment = string.Empty,
					UpdateTime = DateTime.Now
				}).ExecuteCommandAsync();
			else
				changedRowCount = await dbClient.Updateable<KeyValueStorageItem>()
					.SetColumns(nameof(KeyValueStorageItem.Value), writeValue)
					.SetColumns(nameof(KeyValueStorageItem.Comment), comment)
					.SetColumns(nameof(KeyValueStorageItem.UpdateTime), DateTime.Now)
					.Where(t => t.GroupName == groupName && t.Name == name)
					.ExecuteCommandAsync();
			if (changedRowCount <= 0)
				return Result.Err("修改失败 受影响行数为0");
			return Result.OK;
		}
		catch (Exception ex)
		{
			return Result.Err(-1, $"配置更新失败，发生异常! {ex.Message}", ex);
		}
	}

	public Result Delete(string name, string groupName = "")
	{
		using var rentDbClientResult = Rent();
		var dbClient = rentDbClientResult.Value;
		try
		{
			var changedRowCount = dbClient.Deleteable<KeyValueStorageItem>()
				.Where(t => t.GroupName == groupName && t.Name == name)
				.ExecuteCommand();
			if (changedRowCount <= 0)
				return Result.Err("删除失败 受影响行数为0");
			return Result.OK;
		}
		catch (Exception ex)
		{
			return Result.Err(-1, $"删除失败，发生异常! {ex.Message}", ex);
		}
	}

	public async ValueTask<Result> DeleteAsync(string name, string groupName = "")
	{
		using var rentDbClientResult = Rent();
		var dbClient = rentDbClientResult.Value;
		try
		{
			var changedRowCount = await dbClient.Deleteable<KeyValueStorageItem>()
				.Where(t => t.GroupName == groupName && t.Name == name)
				.ExecuteCommandAsync();
			if (changedRowCount <= 0)
				return Result.Err("删除失败 受影响行数为0");
			return Result.OK;
		}
		catch (Exception ex)
		{
			return Result.Err(-1, $"删除失败，发生异常! {ex.Message}", ex);
		}
	}
}