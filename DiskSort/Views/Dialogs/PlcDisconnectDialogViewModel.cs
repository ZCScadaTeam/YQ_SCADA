using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace DiskSortMachine.APP.Views.Dialogs;

public partial class PlcDisconnectDialogViewModel : ViewModelBase
{
    [ObservableProperty]
    private string message = "";
    
    public Action? CloseAction;

    public PlcDisconnectDialogViewModel()
    {
    }

    public PlcDisconnectDialogViewModel(string message)
    {
        Message = message;
    }

    [RelayCommand]
    public void Close()
    {
        CloseAction?.Invoke();
    }
}

