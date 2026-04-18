using DiskSortMachine.APP.Views.Curves.logger;
using NLog;
using NLog.Targets;

namespace DiskSortMachine.APP.Views.Curves.CustomCtrl;

[Target("ViewModelTarget")]
public sealed class ViewModelTarget:TargetWithLayout
{
    public static LogViewModel? LogViewModelInstance { get; set; }
    
    public static UserLogViewModel? UserLogViewModelInstance { get; set; }
    
    

    protected override void Write(LogEventInfo logEvent)
    {
        
        var message = Layout.Render(logEvent);
        var level = logEvent.Level;
        LogViewModelInstance?.Addlog(message,level);
        if (logEvent.LoggerName==AppGlobal.UserLogName)
        {
            UserLogViewModelInstance?.Addlog(logEvent.Message,level);
        }
    }
}