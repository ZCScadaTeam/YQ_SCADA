using System.Collections.ObjectModel;

using Avalonia.Controls.Notifications;
using CommunityToolkit.Mvvm.ComponentModel;
using CurveCollect.APP.Models;
using CurveCollect.APP.Serives;
using DiskSortMachine.APP;
using DiskSortMachine.APP.Views;
using INET.Tools;
using NLog;
using Ursa.Controls;
using ZC;
using ZC.IOC;
using PrintRecipe = CurveCollect.APP.Models.PrintRecipe;

namespace CurveCollect.APP.Views.Curves.CustomCtrl;

public partial class ModelSelectorViewModel:ViewModelBase
{
    [ObservableProperty] private ObservableCollection<string> _formulaNames = [];
    [ObservableProperty] private string? _selectedFormulaName;
    private static readonly string FormulasPath = Environment.CurrentDirectory + "/Assets/Formulas";

    public short ProdId { get; set; } = -1;
    
    [ObservableProperty]
    private PrintRecipe selectedPrintRecipe;
    
    [ObservableProperty]
    private Formula selectedformula;
    
    public FormulaService<Formula> FormulaService { get; set; }

    public event Action<Formula>? ModelChanged;

    public bool ChangeProduct(short formulaId)
    {
        // 通过ID获取配方名称
        if (FormulaService == null)
        {
            _logger.Error("FormulaService 未初始化");
            return false;
        }
        var formulaName = FormulaService.GetFormulaNameById(formulaId);
        
        if (formulaName == null)
        {
            _logger.Error("当前型号:[{0}] 上位机未配置！！！", formulaId);
            return false;
        }

        // 如果已经是当前配方，则不需要切换
        if (SelectedFormulaName == formulaName)
        {
            ProdId=formulaId;
            return false;
        }

        // 切换到新配方
        SelectedFormulaName = formulaName;
        return true;
        
    }

   async partial void OnSelectedFormulaNameChanged(string? formulaName)
    {
        try
        {
            if (string.IsNullOrEmpty(formulaName))
            {
                return;
            }
            if (FormulaService == null)
            {
                _logger.Error("FormulaService 未初始化");
                return;
            }
            var result = FormulaService.Get(formulaName);
            if (result.IsError())
            {
                await MessageBox.ShowAsync(result.Message ?? "", "错误！");
                return;
            }
            result.Value!.Name = formulaName;
            result.Value!.PrintFormula ??= new PrintRecipe();
            var formula = result.Value;
            if (string.IsNullOrEmpty(formula.PrintFormula.Name))
            {
                formula.PrintFormula.Name =formulaName;
            }
            _logger.Info($"切换型号:{formulaName}");
            Selectedformula = result.Value!;
            if (Selectedformula.PrintFormula != null)
            {
                SelectedPrintRecipe = Selectedformula.PrintFormula;
                AppGlobal.CurPrintRecipe = Selectedformula.PrintFormula;
            }
            AppGlobal.CurFormula = Selectedformula;
            short.TryParse(formulaName,out var formulaId);
            _logger.Info($"型号:[{formulaName}]切换成功");
            if (Selectedformula != null)
            {
                ModelChanged?.Invoke(Selectedformula); // ✅ 外部响应
            }
        }
        catch (Exception e)
        {
            _logger.Error(e);
           MainWindow.ShowNotification($"型号切换异常:[{e.Message}]", NotificationType.Error);
        }
    }
    
    [ObservableProperty]
    private string title="型号选择";
    
    
    private readonly AppLogger _logger;
    public ModelSelectorViewModel(
        AppLogger logger,
        FormulaService<Formula> formulaService)
    {
        
        _logger = logger;
        FormulaService = formulaService;
        /*FormulaNames = (Directory.Exists(FormulasPath)
            ? new ObservableCollection<string>(Directory.GetFiles(FormulasPath).Select(Path.GetFileNameWithoutExtension)!)
            : [])!;*/
        FormulaNames = formulaService.FormulaNames;
        // 删除默认选择逻辑，让外部控制初始选择
    }
    
    public ModelSelectorViewModel(
        AppLogger logger)
    {
        _logger = logger;
        FormulaNames = (Directory.Exists(FormulasPath)
            ? new ObservableCollection<string>(Directory.GetFiles(FormulasPath).Select(Path.GetFileNameWithoutExtension)!)
            : [])!;
        // 删除默认选择逻辑，让外部控制初始选择
        _logger?.Warn("ModelSelectorViewModel 使用无参构造函数，FormulaService 未初始化");
    }
    
}