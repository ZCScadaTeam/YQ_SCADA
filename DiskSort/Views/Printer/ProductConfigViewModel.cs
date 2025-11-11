using System.Collections.ObjectModel;
using AppZC.MgnDu.Core.Services;
using Avalonia.Controls;
using Avalonia.Controls.Notifications;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DiskSortMachine.APP.Extensions;
using DiskSortMachine.APP.Models;
using DiskSortMachine.APP.Serives;
using DiskSortMachine.APP.Views.Config;
using DiskSortMachine.APP.Views.Dialogs;
using DiskSortMachine.APP.Views.Query;
using INET.Tools;
using Microsoft.IdentityModel.Tokens;
using Ursa.Controls;
using ZC;
using ZC.IOC;
using PrintRecipe = DiskSortMachine.APP.Models.PrintRecipe;

namespace DiskSortMachine.APP.Views.Printer;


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
			//先进行权限验证
			// 请求管理员权限（使用静态方法，可从ViewModel调用）
			var hasPermission = await AdminPermissionExtensions.RequestAdminPermissionAsync("删除操作需要管理员权限");
        
			if (!hasPermission)
			{
				await MessageDialogExtensions.ShowWarningAsync("权限验证失败，删除操作已取消");
				return;
			}
			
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

		if (!await BtwPathCheckAsync(Formula))
		{
			return;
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

	/// <summary>
	/// 标签路径检查
	/// </summary>
	/// <param name="formula"></param>
	/// <returns></returns>
	private async Task<bool> BtwPathCheckAsync(Formula formula)
	{
		if (formula.MasterPrintFormula.BtwPath.IsNullOrEmpty())
		{
			formula.MasterPrintFormula.BtwPath = Global.DefaultMasterBtwPath;
		}
		
		if (File.Exists(formula.MasterPrintFormula.BtwPath)==false)
		{
			await MessageBox.ShowAsync($"母盘标签模板路径不存在!:[{formula.MasterPrintFormula.BtwPath}]");
			return false;
		}
		
		if (formula.SubPrintFormula.BtwPath.IsNullOrEmpty())
		{
			formula.SubPrintFormula.BtwPath = Global.DefaultSubBtwPath;
		}
		
		if (File.Exists(formula.SubPrintFormula.BtwPath)==false)
		{
			await MessageBox.ShowAsync($"子盘标签模板路径不存在!:[{formula.SubPrintFormula.BtwPath}]");
			return false;
		}
		return true;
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

		if (!await BtwPathCheckAsync(Formula))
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