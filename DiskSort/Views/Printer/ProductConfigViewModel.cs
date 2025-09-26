using System.Collections.ObjectModel;
using AppZC.MgnDu.Core.Models;
using AppZC.MgnDu.Core.Services;
using AppZC.OP110.Models.Cfg;
using AppZC.OP110.Views;
using Avalonia.Controls;
using Avalonia.Controls.Notifications;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DiskSortMachine.APP.Models;
using DiskSortMachine.APP.Serives;
using DiskSortMachine.APP.Extensions;
using INET.Tools;
using Ursa.Controls;
using ZC;
using ZC.IOC;
using FormulaSaveAsOtherDialogViewModel = DiskSortMachine.APP.Views.Config.FormulaSaveAsOtherDialogViewModel;

namespace DiskSortMachine.APP.Views;

using FormulaSaveAsOtherDialogViewModel = Config.FormulaSaveAsOtherDialogViewModel;

public partial class ProductConfigViewModel : ViewModelBase
{
	[ObservableProperty]
	private int _plcNo;
	
	[ObservableProperty] private Formula? _formula;
	[ObservableProperty] private ObservableCollection<string> _formulaNames = [];
	[ObservableProperty] private string? _selectedFormulaName;
	private static readonly string FormulasPath = Environment.CurrentDirectory + "/Assets/Formulas";

	private readonly SubPrintService _subPrintService;
	private readonly MasterPrintService _masterPrintService;

	public ProductConfigViewModel()
	{
		
	}
	private readonly AppLogger _logger;
	public ProductConfigViewModel(
		[Inject(Name = "PrintConfigViewModel")]AppLogger logger,
		FormulaService<Formula>  formulaService,
		SubPrintService  subPrintService,
		MasterPrintService masterPrintService
	
		)
	{
		_logger  = logger;
		_masterPrintService = masterPrintService;
		_subPrintService = subPrintService;
		_formulaService = formulaService;
		FormulaNames = formulaService.FormulaNames;
		PropertyChanged += (sender, args) =>
		{
			if (args.PropertyName != nameof(SelectedFormulaName))
				return;
			if (SelectedFormulaName == null)
			{
				return;
			}
			_ = SwitchFormula(SelectedFormulaName!);
		};
		
		if (FormulaNames.Count==0)
		{
			//添加一个测试配方
			FormulaNames.Add("默认配方");
			Formula = new Formula();
			Formula.SubPrintFormula = new PrintRecipe();
			Formula.MasterPrintFormula = new PrintRecipe();
			Formula.WorkFormula = new WorkRecipe();
			Formula.Name = "默认配方";
			string filePath = Path.Combine(FormulasPath,Formula.Name);
			var result = _formulaService?.Save(Formula,filePath);
			MainWindow.ShowToast("自动创建默认配方");
		}
		SelectedFormulaName = FormulaNames[0];
	}

	public readonly FormulaService<Formula> _formulaService;

	[RelayCommand]
	public void PrintMasterTest()
	{
		_masterPrintService.IsNeedPrint=true;
		bool flag = _masterPrintService.Print();
		if (flag)
		{
			MainWindow.ShowToast("母盘标签打印成功",NotificationType.Success);
		}
		else
		{
			MainWindow.ShowToast("母盘标签打印失败",NotificationType.Error);
		}
	}

	[RelayCommand]
	public void MasterInfoGenerate()
	{
		PrintInfo printInfo = _masterPrintService.GeneratePrintInfo();
		if (printInfo.IsOK==false)
		{
			MainWindow.ShowNotification(printInfo.Msg,NotificationType.Error,TimeSpan.FromSeconds(10));
		}
		else
		{
			MainWindow.ShowNotification(printInfo.PrintOutput,NotificationType.Success,TimeSpan.FromSeconds(10));
		}
	}

	//删除配方
	[RelayCommand]
	public async void RemoveConfig()
	{
		if (Formula!=null)
		{
			var result = await App.MainWindow.ShowConfirmAsync(
				"删除配方", "是否确认要删除此配方？该操作不可撤销。");

			if (!result)
				return;
			
			_logger.Info($"用户删除配方:[{Formula.Name}]");
			_formulaService.Remove(Formula);
			FormulaNames.Remove(Formula.Name);
			MainWindow.ShowToast($"删除配方:[{Formula.Name}]成功",NotificationType.Warning);
		}
	}

	
	[RelayCommand]
	public void SubDiskInfoGenerate()
	{
		PrintInfo printInfo =_subPrintService.GeneratePrintInfo();
		if (printInfo.IsOK==false)
		{
			MainWindow.ShowNotification(printInfo.Msg,NotificationType.Error,TimeSpan.FromSeconds(10));
		}
		else
		{
			MainWindow.ShowNotification(printInfo.PrintOutput,NotificationType.Success,TimeSpan.FromSeconds(10));
		}
	}
		
	[RelayCommand]
	public void PrintSubDiskTest()
	{
		_subPrintService.IsNeedPrint=true;
		bool flag =_subPrintService.Print();
		if (flag)
		{
			MainWindow.ShowToast("子盘标签打印成功",NotificationType.Success);
		}
		else
		{
			MainWindow.ShowToast("子盘标签打印失败",NotificationType.Error);
		}
	}
	
	[RelayCommand]
	public async Task SaveConfig()
	{
		if (Formula is null)
		{
			await MessageBox.ShowAsync("配方为空!");
			return;
		}
		if (SelectedFormulaName is null)
		{
			await MessageBox.ShowAsync("配方名称为空!");
			return;
		}

		if (Formula.Name==null)
		{
			Formula.Name = SelectedFormulaName;
		}

		if (SelectedFormulaName==null)
		{
			await MessageBox.ShowAsync("配方名称为空!");
			return;
		}
		if (string.IsNullOrEmpty(Formula.SubPrintFormula.Name))
		{
			Formula.SubPrintFormula.Name =SelectedFormulaName;
		}
		
		if (string.IsNullOrEmpty(Formula.MasterPrintFormula.Name))
		{
			Formula.MasterPrintFormula.Name =SelectedFormulaName;
		}
		
		if (string.IsNullOrEmpty(Formula.WorkFormula.Name))
		{
			Formula.WorkFormula.Name =SelectedFormulaName;
		}
		string filePath = Path.Combine(FormulasPath,Formula.Name);
		var result = _formulaService.Save(Formula,filePath);
		
		if (result.IsError())
		{
			await MessageBox.ShowAsync(result.Message!, "保存失败！");
			return;
		}

		MainWindow.ShowNotification("保存成功");
	}

	[RelayCommand]
	public async Task SaveConfigAs()
	{
		if (Formula is null)
		{
			await MessageBox.ShowAsync("配方为空!");
			return;
		}

		var options = new DialogOptions()
		{
			Title = "",
			ShowInTaskBar = true,
			IsCloseButtonVisible = false,
			StartupLocation = WindowStartupLocation.CenterScreen,
			CanDragMove = true,
			CanResize = false,
		};
		var vm = new FormulaSaveAsOtherDialogViewModel();
		await Dialog.ShowCustomModal<FormulaSaveAsOtherDialog, FormulaSaveAsOtherDialogViewModel, object>(
			vm,
			options: options);
		if (vm.Name=="")
		{
			return;
		}
		var fullPath = $"{_formulaService.BasePath}/{vm.Name}.json";
		var result = _formulaService.SaveAs(Formula,fullPath);
		if (result.IsError())
		{
			await MessageBox.ShowAsync(result.Message!, "保存失败！");
			return;
		}

		MainWindow.ShowNotification("保存成功");
		var name = vm.Name.ToString();
		if (false == FormulaNames.Contains(name))
		{
			FormulaNames.Add(name);
		}
	}
	
	[RelayCommand]
	public async Task SwitchFormula(string formulaName)
	{
		var result = _formulaService.Get(formulaName);
		if (result.IsError())
		{
			await MessageBox.ShowAsync(result.Message ?? "", "错误！");
			return;
		}
		result.Value!.Name = formulaName;
		result.Value!.SubPrintFormula ??= new PrintRecipe();
		result.Value!.MasterPrintFormula ??= new PrintRecipe();
		result.Value!.WorkFormula ??= new WorkRecipe();
		var formula = result.Value;
		if (string.IsNullOrEmpty(formula.SubPrintFormula.Name))
		{
			formula.SubPrintFormula.Name =formulaName;
		}
		
		if (string.IsNullOrEmpty(formula.MasterPrintFormula.Name))
		{
			formula.MasterPrintFormula.Name =formulaName;
		}
		if (string.IsNullOrEmpty(formula.WorkFormula.Name))
		{
			formula.WorkFormula.Name =formulaName;
		}
		Formula = result.Value!;
	}
	
	[RelayCommand]
	public async Task AddConfig(string formulaName)
	{
		Formula formula = new Formula();
		formula.Name = formulaName;
		formula.SubPrintFormula ??= new PrintRecipe();
		formula.MasterPrintFormula ??= new PrintRecipe();
		formula.WorkFormula ??= new WorkRecipe();
		if (string.IsNullOrEmpty(formula.SubPrintFormula.Name))
		{
			formula.SubPrintFormula.Name =formulaName;
		}
		if (string.IsNullOrEmpty(formula.MasterPrintFormula.Name))
		{
			formula.MasterPrintFormula.Name =formulaName;
		}
		
		if (string.IsNullOrEmpty(formula.WorkFormula.Name))
		{
			formula.WorkFormula.Name =formulaName;
		}
		
		var result = _formulaService.Save(formula);
		if (result.IsError())
		{
			await MessageBox.ShowAsync(result.Message ?? "", "错误！");
			return;
		}
	}
	
	[RelayCommand]
	public void ReflashSubBtw()
	{
		var printService = App.Core.IOC.Get<SubPrintService>();
		bool flag = Formula != null && printService.ReflashTemplate(Formula.SubPrintFormula.BtwPath);
		if (flag == true)
		{
			MainWindow.ShowToast("刷新子盘模版成功...");
		}
		else
		{
			MainWindow.ShowToast("刷新子盘模版失败...",NotificationType.Error);
		}
	}
	
	[RelayCommand]
	public void ReflashMasterBtw()
	{
		var printService = App.Core.IOC.Get<MasterPrintService>();
		bool flag = Formula != null && printService.ReflashTemplate(Formula.MasterPrintFormula.BtwPath);
		if (flag == true)
		{
			MainWindow.ShowToast("刷新母盘模版成功...");
		}
		else
		{
			MainWindow.ShowToast("刷新母盘模版失败...",NotificationType.Error);
		}
	}
}