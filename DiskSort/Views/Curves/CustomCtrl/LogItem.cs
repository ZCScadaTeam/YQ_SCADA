using Avalonia.Controls;
using Avalonia.Media;
using CommunityToolkit.Mvvm.ComponentModel;
using NLog;
using ZC.IOC;

namespace DiskSortMachine.APP.Views.Curves.CustomCtrl;
/*public enum LogLevel { Debug, Info, Error }*/
public partial class LogItem:ViewModelBase
{
    public string Message { get; }
    public DateTime Timestamp { get; }
    [ObservableProperty]
    private bool isContextSelected;
    public string FormattedMessage => $"[{Timestamp:HH:mm:ss}] {Message}";
    public LogLevel Level { get; }
    public IBrush LevelColor
    {
        get
        {
            if (Level == LogLevel.Debug) return Brushes.DarkGray;
            if (Level == LogLevel.Info) return Brushes.Green;
            if (Level == LogLevel.Warn) return Brushes.Orange;
            if (Level == LogLevel.Error) return Brushes.Red;
            if (Level == LogLevel.Fatal) return Brushes.Purple;
            return Brushes.White;
        }
    }
    public LogItem()
    {
        
    }
    public LogItem(string message, LogLevel level)
    {
        Message = message;
        Level = level;
        Timestamp = DateTime.Now;
    }
    public void CopyToClipboard()
    {
        var clipboard = TopLevel.GetTopLevel(App.Core.IOC.Get<MainWindow>())?.Clipboard;
        clipboard?.SetTextAsync("要复制的内容");
    }
}
