using System.Collections.Concurrent;
using System.Linq.Expressions;
using DiskSortMachine.APP.Models;
using DiskSortMachine.APP.Models.Enums;
using INET.Tools;
using SqlSugar;
using ZC;
using ZC.IOC;

namespace DiskSortMachine.APP.Services;

/// <summary>
/// 报警服务 - 用于管理报警记录
/// </summary>
public class AlarmService
{
    private readonly ISqlSugarClient _dbClient;
    private readonly AppLogger _logger;
    private bool _isStarted = false;
    private readonly object _locker = new object();
    
    private CancellationTokenSource _cts = new CancellationTokenSource();
    
    private ConcurrentQueue<AlarmRecord> _alarmQueue = new ConcurrentQueue<AlarmRecord>();

    public AlarmService(
        ISqlSugarClient dbClient,
        [Inject(Name = "AlarmService")] AppLogger logger)
    {
        _logger = logger;
        _dbClient = dbClient;
    }

    public async void Start()
    {
        lock (_locker)
        {
            
            if (_isStarted)
            {
                return;
            }
            _isStarted = true;
        }
        
        Task.Run(async( ) =>
        {
            while (!_cts.IsCancellationRequested)
            {
                try
                {
                  bool isHave =  _alarmQueue.TryDequeue(out var alarmRecord);
                  if (isHave)
                  {
                      if(alarmRecord!=null)
                       await SaveAlarmAsync(alarmRecord);
                      await Task.Delay(50, _cts.Token);
                  }
                  else
                  {
                      await Task.Delay(1000, _cts.Token);
                  }
                }
                catch (Exception e)
                {
                    _logger.Error("启动报警上报监控异常:{}", e);
                    await Task.Delay(3000, _cts.Token);
                }
            }
        });
    }

    public void AddAlarm(AlarmRecord alarmRecord)
    {
        _alarmQueue.Enqueue(alarmRecord);
    }
    
    public void AddAlarmList(List<AlarmRecord> list)
    {
        list.ForEach(AddAlarm);
    }

    /// <summary>
    /// 保存报警记录
    /// </summary>
    public async ValueTask<Result> SaveAlarmAsync(AlarmRecord alarm)
    {
        try
        {
            // 确保日期字符串格式正确
            if (string.IsNullOrEmpty(alarm.AlarmDateStr))
            {
                alarm.AlarmDateStr = alarm.AlarmTime.ToString("yyyy-MM-dd");
            }

            // 设置创建时间
            if (alarm.CreateTime == default)
            {
                alarm.CreateTime = DateTime.Now;
            }

            int result = await _dbClient.Insertable(alarm).ExecuteCommandAsync();
            _logger.Info($"保存报警记录成功: {alarm.AlarmMessage}");
            return Result.OK;
        }
        catch (Exception e)
        {
            _logger.Error($"保存报警记录异常: {e.Message}, 堆栈: {e.StackTrace}");
            return Result.Err($"保存报警记录异常: {e.Message}");
        }
    }

    /// <summary>
    /// 批量保存报警记录
    /// </summary>
    public async ValueTask<Result> SaveAlarmsAsync(List<AlarmRecord> alarms)
    {
        try
        {
            // 确保每条记录的日期字符串格式正确
            foreach (var alarm in alarms)
            {
                if (string.IsNullOrEmpty(alarm.AlarmDateStr))
                {
                    alarm.AlarmDateStr = alarm.AlarmTime.ToString("yyyy-MM-dd");
                }
                if (alarm.CreateTime == default)
                {
                    alarm.CreateTime = DateTime.Now;
                }
            }

            int result = await _dbClient.Insertable(alarms).ExecuteCommandAsync();
            _logger.Info($"批量保存报警记录成功，共 {result} 条");
            return Result.OK;
        }
        catch (Exception e)
        {
            _logger.Error($"批量保存报警记录异常: {e.Message}, 堆栈: {e.StackTrace}");
            return Result.Err($"批量保存报警记录异常: {e.Message}");
        }
    }

    /// <summary>
    /// 查询报警记录
    /// </summary>
    public async ValueTask<List<AlarmRecord>> GetAlarmsAsync(Expression<Func<AlarmRecord, bool>> predicate)
    {
        try
        {
            return await _dbClient.Queryable<AlarmRecord>()
                .Where(predicate)
                .OrderByDescending(a => a.AlarmTime)
                .ToListAsync();
        }
        catch (Exception e)
        {
            _logger.Error($"查询报警记录异常: {e.Message}, 堆栈: {e.StackTrace}");
            return new List<AlarmRecord>();
        }
    }

    /// <summary>
    /// 标记报警为已处理
    /// </summary>
    public async ValueTask<Result> MarkAsHandledAsync(int alarmId, string handlePerson, string? remark = null)
    {
        try
        {
            var alarm = await _dbClient.Queryable<AlarmRecord>()
                .Where(a => a.ID == alarmId)
                .FirstAsync();

            if (alarm == null)
            {
                return Result.Err("报警记录不存在");
            }

            alarm.IsHandled = true;
            alarm.HandleTime = DateTime.Now;
            alarm.HandlePerson = handlePerson;
            if (!string.IsNullOrEmpty(remark))
            {
                alarm.HandleRemark = remark;
            }

            await _dbClient.Updateable(alarm).ExecuteCommandAsync();
            _logger.Info($"报警 {alarmId} 已标记为处理");
            return Result.OK;
        }
        catch (Exception e)
        {
            _logger.Error($"标记报警处理状态异常: {e.Message}, 堆栈: {e.StackTrace}");
            return Result.Err($"标记报警处理状态异常: {e.Message}");
        }
    }

    /// <summary>
    /// 删除报警记录
    /// </summary>
    public async ValueTask<Result> DeleteAlarmAsync(int alarmId)
    {
        try
        {
            await _dbClient.Deleteable<AlarmRecord>()
                .Where(a => a.ID == alarmId)
                .ExecuteCommandAsync();
            
            _logger.Info($"删除报警记录 {alarmId} 成功");
            return Result.OK;
        }
        catch (Exception e)
        {
            _logger.Error($"删除报警记录异常: {e.Message}, 堆栈: {e.StackTrace}");
            return Result.Err($"删除报警记录异常: {e.Message}");
        }
    }

    /// <summary>
    /// 删除指定时间之前的报警记录
    /// </summary>
    public async ValueTask<Result> DeleteAlarmsByDateAsync(DateTime beforeDate)
    {
        try
        {
            int count = await _dbClient.Deleteable<AlarmRecord>()
                .Where(a => a.AlarmTime < beforeDate)
                .ExecuteCommandAsync();
            
            _logger.Info($"删除 {beforeDate:yyyy-MM-dd} 之前的报警记录，共 {count} 条");
            return Result.OK;
        }
        catch (Exception e)
        {
            _logger.Error($"批量删除报警记录异常: {e.Message}, 堆栈: {e.StackTrace}");
            return Result.Err($"批量删除报警记录异常: {e.Message}");
        }
    }

    /// <summary>
    /// 获取未处理报警数量
    /// </summary>
    public async ValueTask<int> GetUnhandledCountAsync()
    {
        try
        {
            return await _dbClient.Queryable<AlarmRecord>()
                .Where(a => a.IsHandled == false)
                .CountAsync();
        }
        catch (Exception e)
        {
            _logger.Error($"获取未处理报警数量异常: {e.Message}");
            return 0;
        }
    }

    /// <summary>
    /// 记录新报警（便捷方法）
    /// </summary>
    public async ValueTask<Result> LogAlarmAsync(
        AlarmType alarmType,
        string alarmMessage,
        int alarmLevel = 2)
    {
        var alarm = new AlarmRecord
        {
            AlarmTime = DateTime.Now,
            AlarmDateStr = DateTime.Now.ToString("yyyy-MM-dd"),
            AlarmType = alarmType,
            AlarmMessage = alarmMessage,
            AlarmLevel = alarmLevel,
            IsHandled = false,
            CreateTime = DateTime.Now
        };

        return await SaveAlarmAsync(alarm);
    }
}

