using DiskSortMachine.APP.DataCollection.Config;
using DiskSortMachine.APP.Models;
using INET.Tools;
using SqlSugar;
using ZC.IOC;

namespace DiskSortMachine.APP.DataCollection.Services;

/// <summary>
/// 数据库服务 - 处理所有数据库操作
/// </summary>
public class DatabaseService : IDisposable
{
    private readonly SqlSugarClient _db;
    private readonly DatabaseConfig _config;
    private readonly AppLogger _logger;
    private readonly SemaphoreSlim _writeLock = new(1, 1);
    private readonly Queue<Func<Task>> _retryQueue = new();
    private bool _disposed = false;

    public DatabaseService(
        DatabaseConfig config,
        [Inject(Name = "DatabaseService")] AppLogger logger)
    {
        _config = config ?? throw new ArgumentNullException(nameof(config));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));

        // 配置 SqlSugar
        _db = new SqlSugarClient(new ConnectionConfig
        {
            ConnectionString = _config.ConnectionString,
            DbType = DbType.Sqlite,
            IsAutoCloseConnection = true,
            InitKeyType = InitKeyType.Attribute,
        });

        // 配置日志
        _db.Aop.OnLogExecuting = (sql, pars) =>
        {
            _logger.Debug($"SQL执行: {sql}");
        };

        _db.Aop.OnError = (exp) =>
        {
            _logger.Error($"SQL执行错误: {exp.Message}, SQL: {exp.Sql}");
        };

        // 初始化数据库
        InitializeDatabase();
    }

    /// <summary>
    /// 初始化数据库表结构
    /// </summary>
    private void InitializeDatabase()
    {
        try
        {
            if (_config.EnableAutoMigration)
            {
                _logger.Info("开始初始化数据库表结构...");

                // 创建表
                _db.CodeFirst.InitTables<AlarmRecord>();
                _db.CodeFirst.InitTables<PlcStatusRecord>();
                _db.CodeFirst.InitTables<AlarmStateCache>();

                _logger.Info("数据库表结构初始化完成");
            }
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "数据库初始化失败");
            throw;
        }
    }

    #region 报警记录操作

    /// <summary>
    /// 插入报警记录
    /// </summary>
    public async Task<int> InsertAlarmRecordAsync(AlarmRecord record)
    {
        return await ExecuteWithRetryAsync(async () =>
        {
            await _writeLock.WaitAsync();
            try
            {
                record.CreateTime = DateTime.Now;
                record.UpdateTime = DateTime.Now;
                var id = await _db.Insertable(record).ExecuteReturnIdentityAsync();
                _logger.Info($"插入报警记录成功: PLC={record.PlcName}, 地址={record.AlarmAddress}, ID={id}");
                return id;
            }
            finally
            {
                _writeLock.Release();
            }
        });
    }

    /// <summary>
    /// 批量插入报警记录
    /// </summary>
    public async Task<int> InsertAlarmRecordsBatchAsync(List<AlarmRecord> records)
    {
        return await ExecuteWithRetryAsync(async () =>
        {
            await _writeLock.WaitAsync();
            try
            {
                var now = DateTime.Now;
                foreach (var record in records)
                {
                    record.CreateTime = now;
                    record.UpdateTime = now;
                }

                var count = await _db.Insertable(records).ExecuteCommandAsync();
                _logger.Info($"批量插入报警记录成功: 数量={count}");
                return count;
            }
            finally
            {
                _writeLock.Release();
            }
        });
    }

    /// <summary>
    /// 更新报警记录
    /// </summary>
    public async Task<bool> UpdateAlarmRecordAsync(AlarmRecord record)
    {
        return await ExecuteWithRetryAsync(async () =>
        {
            await _writeLock.WaitAsync();
            try
            {
                record.UpdateTime = DateTime.Now;
                var result = await _db.Updateable(record).ExecuteCommandAsync() > 0;
                if (result)
                {
                    _logger.Info($"更新报警记录成功: ID={record.ID}");
                }
                return result;
            }
            finally
            {
                _writeLock.Release();
            }
        });
    }

    /// <summary>
    /// 更新报警记录的MES同步状态
    /// </summary>
    public async Task<bool> UpdateAlarmMesSyncStatusAsync(int recordId, bool synced, DateTime? syncTime = null)
    {
        return await ExecuteWithRetryAsync(async () =>
        {
            await _writeLock.WaitAsync();
            try
            {
                var result = await _db.Updateable<AlarmRecord>()
                    .SetColumns(r => new AlarmRecord
                    {
                        IsSyncedToMes = synced,
                        MesSyncTime = syncTime ?? DateTime.Now,
                        UpdateTime = DateTime.Now
                    })
                    .Where(r => r.ID == recordId)
                    .ExecuteCommandAsync() > 0;

                if (result)
                {
                    _logger.Debug($"更新报警MES同步状态成功: ID={recordId}, Synced={synced}");
                }
                return result;
            }
            finally
            {
                _writeLock.Release();
            }
        });
    }

    /// <summary>
    /// 更新报警同步状态（简化方法名）
    /// </summary>
    public async Task<bool> UpdateAlarmSyncStatusAsync(int recordId, bool synced)
    {
        return await UpdateAlarmMesSyncStatusAsync(recordId, synced);
    }

    /// <summary>
    /// 增加MES同步重试次数
    /// </summary>
    public async Task<bool> IncrementMesSyncRetriesAsync(int recordId)
    {
        return await ExecuteWithRetryAsync(async () =>
        {
            await _writeLock.WaitAsync();
            try
            {
                var result = await _db.Updateable<AlarmRecord>()
                    .SetColumns(r => r.MesSyncRetries == r.MesSyncRetries + 1)
                    .SetColumns(r => new AlarmRecord { UpdateTime = DateTime.Now })
                    .Where(r => r.ID == recordId)
                    .ExecuteCommandAsync() > 0;

                return result;
            }
            finally
            {
                _writeLock.Release();
            }
        });
    }

    /// <summary>
    /// 查询报警记录
    /// </summary>
    public async Task<AlarmRecord?> GetAlarmRecordByIdAsync(int id)
    {
        return await _db.Queryable<AlarmRecord>()
            .Where(r => r.ID == id)
            .FirstAsync();
    }

    /// <summary>
    /// 查询未同步到MES的报警记录
    /// </summary>
    public async Task<List<AlarmRecord>> GetUnsyncedAlarmRecordsAsync(int limit = 100)
    {
        return await _db.Queryable<AlarmRecord>()
            .Where(r => r.IsSyncedToMes == false)
            .OrderBy(r => r.CreateTime)
            .Take(limit)
            .ToListAsync();
    }

    /// <summary>
    /// 查询指定时间范围的报警记录
    /// </summary>
    public async Task<List<AlarmRecord>> GetAlarmRecordsByTimeRangeAsync(
        DateTime startTime,
        DateTime endTime,
        string? plcName = null,
        int pageIndex = 1,
        int pageSize = 100)
    {
        var query = _db.Queryable<AlarmRecord>()
            .Where(r => r.ActivationTime >= startTime && r.ActivationTime <= endTime);

        if (!string.IsNullOrEmpty(plcName))
        {
            query = query.Where(r => r.PlcName == plcName);
        }

        return await query
            .OrderByDescending(r => r.ActivationTime)
            .ToPageListAsync(pageIndex, pageSize);
    }

    /// <summary>
    /// 删除指定时间之前的报警记录
    /// </summary>
    public async Task<int> DeleteOldAlarmRecordsAsync(DateTime beforeTime)
    {
        return await ExecuteWithRetryAsync(async () =>
        {
            await _writeLock.WaitAsync();
            try
            {
                var count = await _db.Deleteable<AlarmRecord>()
                    .Where(r => r.CreateTime < beforeTime)
                    .ExecuteCommandAsync();

                _logger.Info($"删除旧报警记录: 数量={count}, 时间早于={beforeTime}");
                return count;
            }
            finally
            {
                _writeLock.Release();
            }
        });
    }

    /// <summary>
    /// 获取最近的报警记录（用于实时监控界面）
    /// </summary>
    public async Task<List<AlarmRecord>> GetRecentAlarmsAsync(int count = 100)
    {
        return await _db.Queryable<AlarmRecord>()
            .OrderByDescending(r => r.ActivationTime)
            .Take(count)
            .ToListAsync();
    }

    #endregion

    #region 状态缓存操作

    /// <summary>
    /// 插入或更新状态缓存
    /// </summary>
    public async Task<bool> UpsertAlarmStateCacheAsync(AlarmStateCache cache)
    {
        return await ExecuteWithRetryAsync(async () =>
        {
            await _writeLock.WaitAsync();
            try
            {
                cache.UpdateTime = DateTime.Now;
                cache.Key = $"{cache.PlcName}_{cache.Address}";

                var existing = await _db.Queryable<AlarmStateCache>()
                    .Where(c => c.Key == cache.Key)
                    .FirstAsync();

                if (existing != null)
                {
                    // 更新
                    var result = await _db.Updateable(cache).ExecuteCommandAsync() > 0;
                    _logger.Debug($"更新状态缓存: Key={cache.Key}, IsActive={cache.IsActive}");
                    return result;
                }
                else
                {
                    // 插入
                    var result = await _db.Insertable(cache).ExecuteCommandAsync() > 0;
                    _logger.Debug($"插入状态缓存: Key={cache.Key}, IsActive={cache.IsActive}");
                    return result;
                }
            }
            finally
            {
                _writeLock.Release();
            }
        });
    }

    /// <summary>
    /// 批量插入或更新状态缓存
    /// </summary>
    public async Task<int> UpsertAlarmStateCachesBatchAsync(List<AlarmStateCache> caches)
    {
        return await ExecuteWithRetryAsync(async () =>
        {
            await _writeLock.WaitAsync();
            try
            {
                var now = DateTime.Now;
                foreach (var cache in caches)
                {
                    cache.UpdateTime = now;
                    cache.Key = $"{cache.PlcName}_{cache.Address}";
                }

                // 使用事务批量处理
                var count = 0;
                await _db.Ado.BeginTranAsync();
                try
                {
                    foreach (var cache in caches)
                    {
                        var existing = await _db.Queryable<AlarmStateCache>()
                            .Where(c => c.Key == cache.Key)
                            .FirstAsync();

                        if (existing != null)
                        {
                            count += await _db.Updateable(cache).ExecuteCommandAsync();
                        }
                        else
                        {
                            count += await _db.Insertable(cache).ExecuteCommandAsync();
                        }
                    }

                    await _db.Ado.CommitTranAsync();
                    _logger.Info($"批量更新状态缓存成功: 数量={count}");
                }
                catch
                {
                    await _db.Ado.RollbackTranAsync();
                    throw;
                }

                return count;
            }
            finally
            {
                _writeLock.Release();
            }
        });
    }

    /// <summary>
    /// 获取状态缓存
    /// </summary>
    public async Task<AlarmStateCache?> GetAlarmStateCacheAsync(string plcName, string address)
    {
        var key = $"{plcName}_{address}";
        return await _db.Queryable<AlarmStateCache>()
            .Where(c => c.Key == key)
            .FirstAsync();
    }

    /// <summary>
    /// 获取指定PLC的所有状态缓存
    /// </summary>
    public async Task<List<AlarmStateCache>> GetAlarmStateCachesByPlcAsync(string plcName)
    {
        return await _db.Queryable<AlarmStateCache>()
            .Where(c => c.PlcName == plcName)
            .ToListAsync();
    }

    /// <summary>
    /// 获取所有状态缓存
    /// </summary>
    public async Task<List<AlarmStateCache>> GetAllAlarmStateCachesAsync()
    {
        return await _db.Queryable<AlarmStateCache>().ToListAsync();
    }

    /// <summary>
    /// 删除状态缓存
    /// </summary>
    public async Task<bool> DeleteAlarmStateCacheAsync(string plcName, string address)
    {
        return await ExecuteWithRetryAsync(async () =>
        {
            await _writeLock.WaitAsync();
            try
            {
                var key = $"{plcName}_{address}";
                var result = await _db.Deleteable<AlarmStateCache>()
                    .Where(c => c.Key == key)
                    .ExecuteCommandAsync() > 0;

                if (result)
                {
                    _logger.Debug($"删除状态缓存: Key={key}");
                }
                return result;
            }
            finally
            {
                _writeLock.Release();
            }
        });
    }

    #endregion

    #region PLC状态记录操作

    /// <summary>
    /// 插入PLC状态记录
    /// </summary>
    public async Task<int> InsertPlcStatusRecordAsync(PlcStatusRecord record)
    {
        return await ExecuteWithRetryAsync(async () =>
        {
            await _writeLock.WaitAsync();
            try
            {
                record.RecordTime = DateTime.Now;
                var id = await _db.Insertable(record).ExecuteReturnIdentityAsync();
                _logger.Debug($"插入PLC状态记录: PLC={record.PlcName}, ID={id}");
                return id;
            }
            finally
            {
                _writeLock.Release();
            }
        });
    }

    /// <summary>
    /// 查询最新的PLC状态记录
    /// </summary>
    public async Task<PlcStatusRecord?> GetLatestPlcStatusRecordAsync(string plcName)
    {
        return await _db.Queryable<PlcStatusRecord>()
            .Where(r => r.PlcName == plcName)
            .OrderByDescending(r => r.RecordTime)
            .FirstAsync();
    }

    /// <summary>
    /// 查询所有PLC的最新状态
    /// </summary>
    public async Task<List<PlcStatusRecord>> GetAllLatestPlcStatusRecordsAsync()
    {
        // 获取所有不同的PLC名称
        var plcNames = await _db.Queryable<PlcStatusRecord>()
            .GroupBy(r => r.PlcName)
            .Select(r => r.PlcName)
            .ToListAsync();

        var results = new List<PlcStatusRecord>();
        foreach (var plcName in plcNames)
        {
            var latest = await GetLatestPlcStatusRecordAsync(plcName);
            if (latest != null)
            {
                results.Add(latest);
            }
        }

        return results;
    }

    /// <summary>
    /// 删除指定时间之前的PLC状态记录
    /// </summary>
    public async Task<int> DeleteOldPlcStatusRecordsAsync(DateTime beforeTime)
    {
        return await ExecuteWithRetryAsync(async () =>
        {
            await _writeLock.WaitAsync();
            try
            {
                var count = await _db.Deleteable<PlcStatusRecord>()
                    .Where(r => r.RecordTime < beforeTime)
                    .ExecuteCommandAsync();

                _logger.Info($"删除旧PLC状态记录: 数量={count}, 时间早于={beforeTime}");
                return count;
            }
            finally
            {
                _writeLock.Release();
            }
        });
    }

    #endregion

    #region 事务处理

    /// <summary>
    /// 执行事务操作
    /// </summary>
    public async Task<T> ExecuteInTransactionAsync<T>(Func<Task<T>> action)
    {
        await _writeLock.WaitAsync();
        try
        {
            await _db.Ado.BeginTranAsync();
            try
            {
                var result = await action();
                await _db.Ado.CommitTranAsync();
                _logger.Debug("事务执行成功");
                return result;
            }
            catch (Exception ex)
            {
                await _db.Ado.RollbackTranAsync();
                _logger.Error(ex, "事务执行失败，已回滚");
                throw;
            }
        }
        finally
        {
            _writeLock.Release();
        }
    }

    #endregion

    #region 错误恢复

    /// <summary>
    /// 带重试的执行方法
    /// </summary>
    private async Task<T> ExecuteWithRetryAsync<T>(Func<Task<T>> action)
    {
        var retries = 0;
        while (true)
        {
            try
            {
                return await action();
            }
            catch (Exception ex)
            {
                retries++;
                if (retries >= _config.MaxRetries)
                {
                    _logger.Error(ex, $"数据库操作失败，已达最大重试次数: {retries}");
                    throw;
                }

                _logger.Warn($"数据库操作失败，正在重试: {retries}/{_config.MaxRetries}, 错误: {ex.Message}");

                await Task.Delay(_config.RetryDelayMs * retries);
            }
        }
    }

    /// <summary>
    /// 将操作加入重试队列
    /// </summary>
    public void QueueForRetry(Func<Task> action)
    {
        lock (_retryQueue)
        {
            if (_retryQueue.Count < 1000) // 限制队列大小
            {
                _retryQueue.Enqueue(action);
                _logger.Debug($"操作已加入重试队列，当前队列大小: {_retryQueue.Count}");
            }
            else
            {
                _logger.Warn("重试队列已满，丢弃操作");
            }
        }
    }

    /// <summary>
    /// 处理重试队列
    /// </summary>
    public async Task ProcessRetryQueueAsync()
    {
        while (true)
        {
            Func<Task>? action = null;
            lock (_retryQueue)
            {
                if (_retryQueue.Count > 0)
                {
                    action = _retryQueue.Dequeue();
                }
            }

            if (action == null)
            {
                break;
            }

            try
            {
                await action();
                _logger.Debug("重试队列操作执行成功");
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "重试队列操作执行失败");
                // 重新加入队列
                QueueForRetry(action);
            }
        }
    }

    #endregion

    #region 资源释放

    public void Dispose()
    {
        if (!_disposed)
        {
            _db?.Dispose();
            _writeLock?.Dispose();
            _disposed = true;
            _logger.Info("DatabaseService已释放");
        }
    }

    #endregion
}

