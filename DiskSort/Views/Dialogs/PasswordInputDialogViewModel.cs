using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace DiskSortMachine.APP.Views.Dialogs;

public partial class PasswordInputDialogViewModel : ViewModelBase
{
    [ObservableProperty]
    private string title = "管理员权限验证";

    [ObservableProperty]
    private string password = "";

    [ObservableProperty]
    private string errorMessage = "";

    [ObservableProperty]
    private bool hasError = false;

    public Action<string?>? CloseAction;

    public PasswordInputDialogViewModel()
    {
    }

    public PasswordInputDialogViewModel(string title)
    {
        Title = title;
    }

    [RelayCommand]
    public void Confirm()
    {
        if (string.IsNullOrWhiteSpace(Password))
        {
            ErrorMessage = "密码不能为空";
            HasError = true;
            return;
        }

        HasError = false;
        CloseAction?.Invoke(Password);
    }

    [RelayCommand]
    public void Cancel()
    {
        CloseAction?.Invoke(null);
    }
}

