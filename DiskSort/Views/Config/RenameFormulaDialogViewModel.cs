using CommunityToolkit.Mvvm.ComponentModel;
using CurveCollect.APP.Views;
using DiskSortMachine.APP.Views;

namespace CurveCollect.APP.Views.Config;

public partial class RenameFormulaDialogViewModel : ViewModelBase
{
    /// <summary>
    /// 新的配方名称
    /// </summary>
    [ObservableProperty]
    private string newFormulaName = "";

    /// <summary>
    /// 错误消息
    /// </summary>
    [ObservableProperty]
    private string errorMessage = "";

    /// <summary>
    /// 是否确认
    /// </summary>
    [ObservableProperty]
    private bool isOK = false;

    /// <summary>
    /// 用于检查配方名称是否存在的委托
    /// </summary>
    private Func<string, bool>? _existsChecker;

    /// <summary>
    /// 配置验证参数
    /// </summary>
    /// <param name="existsChecker">检查配方是否存在的委托</param>
    public void ConfigureValidation(Func<string, bool> existsChecker)
    {
        _existsChecker = existsChecker;
    }

    /// <summary>
    /// 设置初始值
    /// </summary>
    /// <param name="initialValue">初始值</param>
    public void SetInitialValue(string initialValue)
    {
        NewFormulaName = initialValue;
        ErrorMessage = "";
    }

    /// <summary>
    /// 验证输入
    /// </summary>
    public void Validate()
    {
        ErrorMessage = "";

        // 检查名称是否为空
        if (string.IsNullOrWhiteSpace(NewFormulaName))
        {
            ErrorMessage = "配方名称不能为空";
            return;
        }

        // 检查名称是否包含非法字符
        var invalidChars = new[] { '\\', '/', ':', '*', '?', '"', '<', '>', '|' };
        if (NewFormulaName.Any(c => invalidChars.Contains(c)))
        {
            ErrorMessage = "配方名称包含非法字符";
            return;
        }

        // 检查名称长度
        if (NewFormulaName.Length > 255)
        {
            ErrorMessage = "配方名称过长（最多255个字符）";
            return;
        }

        // 使用自定义检查器验证
        if (_existsChecker != null && _existsChecker(NewFormulaName))
        {
            ErrorMessage = "配方名称已存在";
            return;
        }

        // 验证通过
        IsOK = true;
    }
}
