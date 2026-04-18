using System.Collections.ObjectModel;
using System.Text.Json;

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
    private static readonly string LastSelectedPath = Path.Combine(
        Environment.CurrentDirectory,
        "Assets",
        "Configs",
        "ModelSelectorState.json");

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

            SaveLastSelectedFormulaName(formulaName);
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
        RestoreLastSelectedFormulaName();
    }
    
    public ModelSelectorViewModel(
        AppLogger logger)
    {
        _logger = logger;
        FormulaNames = (Directory.Exists(FormulasPath)
            ? new ObservableCollection<string>(Directory.GetFiles(FormulasPath).Select(Path.GetFileNameWithoutExtension)!)
            : [])!;
        RestoreLastSelectedFormulaName();
        _logger?.Warn("ModelSelectorViewModel 使用无参构造函数，FormulaService 未初始化");
    }

    private void RestoreLastSelectedFormulaName()
    {
        try
        {
            if (!File.Exists(LastSelectedPath))
            {
                return;
            }

            var json = File.ReadAllText(LastSelectedPath);
            var state = JsonSerializer.Deserialize<ModelSelectorState>(json);
            if (state is null || string.IsNullOrWhiteSpace(state.LastSelectedFormulaName))
            {
                return;
            }

            var last = state.LastSelectedFormulaName.Trim();
            if (FormulaNames.Contains(last))
            {
                SelectedFormulaName = last;
                _logger.Info($"已恢复上次型号配方: {last}");
            }
        }
        catch (Exception ex)
        {
            _logger.Warn($"恢复上次型号配方失败: {ex.Message}");
        }
    }

    private void SaveLastSelectedFormulaName(string formulaName)
    {
        try
        {
            var dir = Path.GetDirectoryName(LastSelectedPath);
            if (!string.IsNullOrWhiteSpace(dir) && !Directory.Exists(dir))
            {
                Directory.CreateDirectory(dir);
            }

            var json = JsonSerializer.Serialize(
                new ModelSelectorState { LastSelectedFormulaName = formulaName },
                new JsonSerializerOptions { WriteIndented = true });
            File.WriteAllText(LastSelectedPath, json);
        }
        catch (Exception ex)
        {
            _logger.Warn($"保存上次型号配方失败: {ex.Message}");
        }
    }

    private sealed class ModelSelectorState
    {
        public string LastSelectedFormulaName { get; set; } = "";
    }
}