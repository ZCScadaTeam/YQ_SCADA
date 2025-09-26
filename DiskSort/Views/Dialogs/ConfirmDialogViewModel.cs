using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace DiskSortMachine.APP.Views.Dialogs;

public partial class ConfirmDialogViewModel(string title, string message) : ViewModelBase
{
    [ObservableProperty]
    private string title = title;
    
    
    [ObservableProperty]
    private string message = message;
    
    public Action<bool>? CloseAction;

    public ConfirmDialogViewModel(string message):this("确认框",message)
    {
        
    }

    public ConfirmDialogViewModel():this("确认框","请确认是否继续操作？")
    {
       
    }


    [RelayCommand]
    public void Confirm()
    {
        CloseAction?.Invoke(true);
    }

    [RelayCommand]
    public void Cancel()
    {
        CloseAction?.Invoke(false);
    }
}