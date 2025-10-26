using Avalonia.Media;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace DiskSortMachine.APP.Views.Dialogs;

public partial class MessageDialogViewModel : ViewModelBase
{
    [ObservableProperty]
    private string title = "提示";
    
    [ObservableProperty]
    private string message = "";
    
    [ObservableProperty]
    private MessageType messageType = MessageType.Info;
    
    public Action? CloseAction;

    public MessageDialogViewModel()
    {
    }

    public MessageDialogViewModel(string message, string title = "提示", MessageType messageType = MessageType.Info)
    {
        Message = message;
        Title = title;
        MessageType = messageType;
    }

    /// <summary>
    /// 根据消息类型获取图标类型
    /// </summary>
    public string IconKind => MessageType switch
    {
        MessageType.Info => "InformationOutline",
        MessageType.Success => "CheckCircleOutline",
        MessageType.Warning => "AlertCircleOutline",
        MessageType.Error => "CloseCircleOutline",
        _ => "InformationOutline"
    };

    /// <summary>
    /// 根据消息类型获取主题颜色
    /// </summary>
    public IBrush ThemeColor => MessageType switch
    {
        MessageType.Info => new SolidColorBrush(Color.Parse("#0078D4")),      // 蓝色
        MessageType.Success => new SolidColorBrush(Color.Parse("#28A745")),   // 绿色
        MessageType.Warning => new SolidColorBrush(Color.Parse("#FF6B00")),   // 橙色
        MessageType.Error => new SolidColorBrush(Color.Parse("#DC3545")),     // 红色
        _ => new SolidColorBrush(Color.Parse("#0078D4"))
    };

    /// <summary>
    /// 根据消息类型获取悬停颜色
    /// </summary>
    public string HoverColor => MessageType switch
    {
        MessageType.Info => "#1890FF",
        MessageType.Success => "#36C759",
        MessageType.Warning => "#FF8520",
        MessageType.Error => "#E84655",
        _ => "#1890FF"
    };

    /// <summary>
    /// 根据消息类型获取类型名称
    /// </summary>
    public string TypeName => MessageType switch
    {
        MessageType.Info => "信息",
        MessageType.Success => "成功",
        MessageType.Warning => "警告",
        MessageType.Error => "错误",
        _ => "提示"
    };

    [RelayCommand]
    public void Confirm()
    {
        CloseAction?.Invoke();
    }
}

