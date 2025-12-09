using INET.Tools;
using ZC.TaskService;

namespace DiskSortMachine.APP.Services;

public abstract class OpStationServiceBase : MainTaskService
{
    public AppLogger Logger { get; }

    public OpStationServiceBase(AppLogger logger) : base(logger.Name)
    {
        Logger = logger;
    }
    
    
}