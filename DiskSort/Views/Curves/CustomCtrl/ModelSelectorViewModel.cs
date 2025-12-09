using System.Collections.ObjectModel;
using AppZC.MgnDu.Core.Models;
using AppZC.MgnDu.Core.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using DiskSortMachine.APP.Models;
using DiskSortMachine.APP.Services;
using DiskSortMachine.APP.Views.Curves.Model;
using Ursa.Controls;
using ZC;
using PrintRecipe = DiskSortMachine.APP.Models.PrintRecipe;

namespace DiskSortMachine.APP.Views.Curves.CustomCtrl;

public partial class ModelSelectorViewModel:ViewModelBase
{
    [ObservableProperty] private ObservableCollection<string> _formulaNames = [];
    [ObservableProperty] private string? _selectedFormulaName;
    private static readonly string FormulasPath = Environment.CurrentDirectory + "/Assets/Formulas";

    [ObservableProperty]
    private PrintRecipe selectedMasterPrintRecipe;
    
    [ObservableProperty]
    private PrintRecipe selectedSubPrintRecipe;
    
    [ObservableProperty]
    private WorkRecipe selectedWorkRecipe;
    
    [ObservableProperty]
    private Formula selectedformula;
    
    public required FormulaService<Formula> FormulaService { get; init; }
    
    
    public event Action<Formula>? SelectedModelUpdated;

    public event Action<Formula>? ModelChanged;

   async partial void OnSelectedFormulaNameChanged(string? formulaName)
    {
        if (string.IsNullOrEmpty(formulaName))
        {
            return;
        }
        var result = FormulaService.Get(formulaName);
        if (result.IsError())
        {
            await MessageBox.ShowAsync(result.Message ?? "", "错误！");
            return;
        }
        result.Value!.Name = formulaName;
        result.Value!.SubPrintFormula ??= new PrintRecipe();
        var formula = result.Value;
        if (string.IsNullOrEmpty(formula.SubPrintFormula.Name))
        {
            formula.SubPrintFormula.Name =formulaName;
        }
        Selectedformula = result.Value!;
        SelectedMasterPrintRecipe= Selectedformula.MasterPrintFormula;
        SelectedSubPrintRecipe = Selectedformula.SubPrintFormula;

        SelectedWorkRecipe = Selectedformula.WorkFormula;
        Global.CurrentWorkRecipe = Selectedformula.WorkFormula;
        Global.CurMasterPrintRecipe = Selectedformula.MasterPrintFormula;
        Global.CurSubPrintRecipe = Selectedformula.SubPrintFormula;
        Global.CurFormula = Selectedformula;
        ModelChanged?.Invoke(Selectedformula); // ✅ 外部响应
    }
    
    [ObservableProperty]
    private string title="型号选择";
    
    public ModelSelectorViewModel(FormulaService<Formula> formulaService)
    {
        FormulaService = formulaService;
        /*FormulaNames = (Directory.Exists(FormulasPath)
            ? new ObservableCollection<string>(Directory.GetFiles(FormulasPath).Select(Path.GetFileNameWithoutExtension)!)
            : [])!;*/
        FormulaNames =formulaService.FormulaNames;
        if (FormulaNames.Count>0)
        {
            SelectedFormulaName = FormulaNames[0];
        }
        formulaService.FormulaUpdated += FormulaServiceOnFormulaUpdated;
    }

    private void FormulaServiceOnFormulaUpdated(Formula formula)
    {
        if (formula.Name==SelectedFormulaName)
        {
            SelectedModelUpdated?.Invoke(formula);
        }
    }

    public ModelSelectorViewModel()
    {
        FormulaNames = (Directory.Exists(FormulasPath)
            ? new ObservableCollection<string>(Directory.GetFiles(FormulasPath).Select(Path.GetFileNameWithoutExtension)!)
            : [])!;
        if (FormulaNames.Count>0)
        {
            SelectedFormulaName = FormulaNames[0];
        }
    }
    
}