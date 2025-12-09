using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DiskSortMachine.APP.Services;
using ZC.IOC;

namespace DiskSortMachine.APP.Views.Dialogs;

public partial class ChangePasswordDialogViewModel : ViewModelBase
{
    [ObservableProperty]
    private string title = "修改管理员密码";

    [ObservableProperty]
    private string currentPassword = "";

    [ObservableProperty]
    private string newPassword = "";

    [ObservableProperty]
    private string confirmPassword = "";

    [ObservableProperty]
    private string errorMessage = "";

    [ObservableProperty]
    private bool hasError = false;

    private readonly AdminPermissionService _adminPermissionService;

    public Action<bool>? CloseAction;

    public ChangePasswordDialogViewModel()
    {
        _adminPermissionService = App.Core.IOC.Get<AdminPermissionService>();
    }

    [RelayCommand]
    public void Confirm()
    {
        HasError = false;
        ErrorMessage = "";

        // 验证当前密码
        if (string.IsNullOrWhiteSpace(CurrentPassword))
        {
            ErrorMessage = "请输入当前密码";
            HasError = true;
            return;
        }

        if (!_adminPermissionService.VerifyPassword(CurrentPassword))
        {
            ErrorMessage = "当前密码不正确";
            HasError = true;
            return;
        }

        // 验证新密码
        if (string.IsNullOrWhiteSpace(NewPassword))
        {
            ErrorMessage = "新密码不能为空";
            HasError = true;
            return;
        }

        if (NewPassword.Length < 4)
        {
            ErrorMessage = "新密码长度至少为4位";
            HasError = true;
            return;
        }

        // 验证确认密码
        if (NewPassword != ConfirmPassword)
        {
            ErrorMessage = "两次输入的新密码不一致";
            HasError = true;
            return;
        }

        // 验证新密码不能与当前密码相同
        if (CurrentPassword == NewPassword)
        {
            ErrorMessage = "新密码不能与当前密码相同";
            HasError = true;
            return;
        }

        // 设置新密码
        if (_adminPermissionService.SetPassword(NewPassword))
        {
            CloseAction?.Invoke(true);
        }
        else
        {
            ErrorMessage = "密码修改失败，请重试";
            HasError = true;
        }
    }

    [RelayCommand]
    public void Cancel()
    {
        CloseAction?.Invoke(false);
    }
}

