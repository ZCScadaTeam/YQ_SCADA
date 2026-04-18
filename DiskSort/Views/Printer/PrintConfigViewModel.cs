using System.Collections.ObjectModel;

using Avalonia.Controls;
using Avalonia.Controls.Notifications;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CurveCollect.APP.Models;
using CurveCollect.APP.Serives;
using CurveCollect.APP.Views.Config;
using DiskSortMachine.APP.Models;
using DiskSortMachine.APP.Services;
using DiskSortMachine.APP.Views;
using DiskSortMachine.APP.Views.Config;
using INET.Tools;
using Newtonsoft.Json;
using Ursa.Controls;
using ZC;
using ZC.IOC;
using PrintRecipe = CurveCollect.APP.Models.PrintRecipe;

namespace CurveCollect.APP.Views.Printer;

public partial class PrintConfigViewModel : ViewModelBase
{
	[ObservableProperty] private Formula? _formula;
	[ObservableProperty] private ObservableCollection<string> _formulaNames = [];
	[ObservableProperty] private string? _selectedFormulaName;
	private static readonly string FormulasPath = Environment.CurrentDirectory + "/Assets/Formulas";
	
	[ObservableProperty]
	[NotifyPropertyChangedFor(nameof(PrintDisplayMode))]
	private bool isTestPrint = false;

	public string PrintDisplayMode => IsTestPrint ? "标签重打" : "测试打印";

	private readonly AppLogger _logger;
	
	private readonly PrintService _printService;
	
	private readonly MarkPrintCodeGenerator _markPrintCodeGenerator;


	[ObservableProperty]
	private int plcNo=0;

	/// <summary>
	/// 是否可以删除配方
	/// </summary>
	[ObservableProperty]
	private bool canDeleteFormula = false;

	/// <summary>
	/// 是否可以重命名配方
	/// </summary>
	[ObservableProperty]
	private bool canRenameFormula = false;

	public PrintConfigViewModel()
	{
	}
	public PrintConfigViewModel(FormulaService<Formula>  formulaService,
		[Inject(SpecialName = "LeftPrintService")]  PrintService  printService,
		[Inject(SpecialName = "LeftMarkPrintCodeGenerator")]MarkPrintCodeGenerator markPrintCodeGenerator,
		[Inject(Name = "PrintConfigViewModel")]AppLogger logger
		)
	{
		_logger = logger;
		_printService = printService;
		_formulaService = formulaService;
		_markPrintCodeGenerator =markPrintCodeGenerator;
		FormulaNames = formulaService.FormulaNames;
		PropertyChanged += (sender, args) =>
		{
			if (args.PropertyName == nameof(PrintConfigViewModel.SelectedFormulaName))
			{
				if (SelectedFormulaName == null)
				{
					CanDeleteFormula = false;
					CanRenameFormula = false;
					return;
				}
				// 启用删除和重命名按钮
				CanDeleteFormula = FormulaNames.Count > 1; // 至少保留一个配方
				CanRenameFormula = true;
				_ = SwitchFormula(SelectedFormulaName!);
			}
		};
		
		if (FormulaNames.Count==0)
		{
			//添加一个测试配方
			FormulaNames.Add("0");
			Formula = new Formula();
			Formula.PrintFormula = new PrintRecipe();
			Formula.RePrintFormula = new PrintRecipe();
			Formula.Name = "0";
			string filePath = Path.Combine(FormulasPath,Formula.Name);
			var result = _formulaService?.Save(Formula,filePath);
			MainWindow.ShowToast("自动创建默认配方");
		}
		SelectedFormulaName = FormulaNames[0];
	}

	public readonly FormulaService<Formula> _formulaService;

	[RelayCommand]
	public void PrintTest()
	{
		_printService.IsNeedPrint=true;

		if (IsTestPrint==false)// 字符模版模式
		{
			bool result =_printService.Print(Formula.PrintFormula);
			if (result==false)
			{
				MainWindow.ShowNotification("打印失败...",NotificationType.Error);
				return;
			}
			else
			{
				MainWindow.ShowNotification("打印成功!!!",NotificationType.Success);
			}
		}
		else //重打模式
		{
			if (Formula ==null)
			{
				MainWindow.ShowNotification("打印配方为空",NotificationType.Error);
				return;
			}
			bool result =_printService.RePrint(Formula.RePrintFormula);
			if (result==false)
			{
				MainWindow.ShowNotification("打印失败...",NotificationType.Error);
				return;
			}
			else
			{
				MainWindow.ShowNotification("补打成功!!!",NotificationType.Success);
			}
		}
	}
	
	int GetMaxIntegerByDigits(int digits)
	{
		if (digits <= 0) throw new ArgumentException("位数必须大于0");
		return (int)Math.Pow(10, digits) - 1;
	}
	
	[RelayCommand]
	public async Task ChangeSerial()
	{
		
		int serial=0;
		// 创建ViewModel并配置验证规则
		var viewModel = new SerialNumberEditDialogViewModel(_logger,_markPrintCodeGenerator);
		viewModel.IsOK = false;
		_markPrintCodeGenerator.Formula = Formula?.PrintFormula;
		if (_markPrintCodeGenerator.Formula != null)
		{
			var length = _markPrintCodeGenerator.Formula.序列号长度;
			// 配置验证参数：最大长度8位，最大值99999999，自定义标题
			int max = GetMaxIntegerByDigits(length);
			viewModel.ConfigureValidation(
				maxLength: length, 
				maxValue:max,
				title: "修改产品流水号"
			);
		}
		else
		{
			return;
		}

		//找到当前流水号
		var serialResult = _markPrintCodeGenerator.GetSerial();
		if (serialResult.IsError())
		{
			_logger.Error("查找流水号失败！原因={}", serialResult.Message);
		}
		_logger.Info($"获取当前流水号:[{serialResult.Value}]");
		// 设置初始值
		viewModel.SetInitialValue(serialResult.Value);
        
		// 配置对话框选项
		var options = new DialogOptions
		{
			Title = "",
			ShowInTaskBar = true,
			IsCloseButtonVisible = false,
			StartupLocation = WindowStartupLocation.CenterScreen,
			CanDragMove = true,
			CanResize = false,
		};
        
		// 显示对话框
	   await Dialog.ShowCustomModal<SerialNumberEditDialog, SerialNumberEditDialogViewModel, object>(
			viewModel,
			options: options);
	   if (viewModel.IsOK)
	   {
		   _logger.Info($"流水号更新成功:[{serialResult.Value}]->[{viewModel.SerialNumber}]");
	   }
	   else
	   {
		   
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

		if (Formula.Name==null)
		{
			Formula.Name = SelectedFormulaName;
		}

		if (SelectedFormulaName==null)
		{
			await MessageBox.ShowAsync("配方名称为空!");
			return;
		}
		if (string.IsNullOrEmpty(Formula.PrintFormula.Name))
		{
			Formula.PrintFormula.Name =SelectedFormulaName;
		}
		
		if (Formula.RePrintFormula==null)
		{
			Formula.RePrintFormula = JsonConvert.DeserializeObject<PrintRecipe>(
				JsonConvert.SerializeObject(Formula.PrintFormula));
			Formula.RePrintFormula ??= new PrintRecipe();
		}
		Formula.ID = PlcNo;
		//string fileDir = Environment.CurrentDirectory + "/Assets/Formulas";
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
		Formula.ID = PlcNo;
		
		// ✅ 同步配方内部的Name属性（防止名称冲突）
		SyncFormulaNames(Formula, vm.Name);
		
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
		try
		{
			var result = _formulaService.Get(formulaName);
			if (result.IsError())
			{
				PlcNo = 0;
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

			if (formula.RePrintFormula==null)
			{
				formula.RePrintFormula = JsonConvert.DeserializeObject<PrintRecipe>(
					JsonConvert.SerializeObject(formula.PrintFormula));
				formula.RePrintFormula ??= new PrintRecipe();
			}
			Formula = result.Value!;
			PlcNo = Formula.ID;
		}
		catch (Exception e)
		{
			MainWindow.ShowNotification("保存配方异常",NotificationType.Error);
			_logger.Error($"切换配方异常:{e.Message} :\n{e.StackTrace}");
		}
	}
	
	[RelayCommand]
	public async Task AddConfig(string formulaName)
	{
		try
		{
			Formula formula = new Formula();
			formula.Name = formulaName;
			formula.PrintFormula ??= new PrintRecipe();
			if (string.IsNullOrEmpty(formula.PrintFormula.Name))
			{
				formula.PrintFormula.Name =formulaName;
			}

			if (formula.RePrintFormula==null)
			{
				formula.RePrintFormula = JsonConvert.DeserializeObject<PrintRecipe>(
					JsonConvert.SerializeObject(formula.PrintFormula));
				formula.RePrintFormula ??= new PrintRecipe();
			}
		
			var result = _formulaService.Save(formula);
			if (result.IsError())
			{
				await MessageBox.ShowAsync(result.Message ?? "", "错误！");
				return;
			}
		}
		catch (Exception e)
		{
			MainWindow.ShowNotification("保存配方异常",NotificationType.Error);
			_logger.Error($"保存配方异常:{e.Message} :\n{e.StackTrace}");
		}
	}

	/// <summary>
	/// 删除配方命令
	/// </summary>
	[RelayCommand]
	public async Task DeleteFormula()
	{
		if (SelectedFormulaName == null || Formula == null)
		{
			await MessageBox.ShowAsync("请先选择要删除的配方！");
			return;
		}

		// 显示确认对话框
		var result = await MessageBox.ShowAsync(
			$"确定要删除配方 '{SelectedFormulaName}' 吗？此操作不可撤销。",
			"删除确认",button:MessageBoxButton.YesNo);

		if (result != MessageBoxResult.Yes)
		{
			return;
		}

		try
		{
			// 显示密码验证对话框
			var passwordResult = await ShowAdminPasswordDialog();
			if (string.IsNullOrEmpty(passwordResult))
			{
				MainWindow.ShowNotification("密码验证已取消", NotificationType.Warning);
				return;
			}

			// 验证密码（这里使用简单的密码，实际应该使用更安全的方式）
			const string AdminPassword = "admin123"; // 可以改为从配置文件读取
			if (passwordResult != AdminPassword)
			{
				MainWindow.ShowNotification("密码错误，删除失败", NotificationType.Error);
				return;
			}

			// 备份配方到Deleted文件夹
			var backupResult = await BackupFormulaBeforeDelete(SelectedFormulaName);
			if (!backupResult)
			{
				MainWindow.ShowNotification("备份配方失败，删除已取消", NotificationType.Error);
				return;
			}

			// 调用FormulaService删除配方
			var deleteResult = _formulaService.Delete(SelectedFormulaName);
			if (deleteResult.IsError())
			{
				await MessageBox.ShowAsync(deleteResult.Message ?? "删除失败", "错误");
				return;
			}

			// 如果删除成功，选择列表中的下一个配方
			if (FormulaNames.Count > 0)
			{
				SelectedFormulaName = FormulaNames[0];
			}
			else
			{
				// 如果没有配方了，创建默认配方
				FormulaNames.Add("0");
				Formula = new Formula();
				Formula.PrintFormula = new PrintRecipe();
				Formula.RePrintFormula = new PrintRecipe();
				Formula.Name = "0";
				string filePath = Path.Combine(FormulasPath, Formula.Name);
				var saveResult = _formulaService.Save(Formula, filePath);
				SelectedFormulaName = "0";
				MainWindow.ShowNotification("已创建默认配方", NotificationType.Information);
			}

			MainWindow.ShowNotification($"配方 '{SelectedFormulaName}' 已删除", NotificationType.Success);
		}
		catch (Exception ex)
		{
			MainWindow.ShowNotification("删除配方异常", NotificationType.Error);
			_logger.Error(ex, $"删除配方异常: {ex.Message}");
		}
	}

	/// <summary>
	/// 显示管理员密码验证对话框
	/// </summary>
	private async Task<string?> ShowAdminPasswordDialog()
	{
		var options = new DialogOptions
		{
			Title = "管理员密码验证",
			ShowInTaskBar = true,
			IsCloseButtonVisible = false,
			StartupLocation = WindowStartupLocation.CenterScreen,
			CanDragMove = true,
			CanResize = false,
		};

		var result = await Dialog.ShowCustomModal<AdminPasswordDialog, object, string>(
			null,
			options: options);

		return result;
	}

	/// <summary>
	/// 备份配方到Deleted文件夹
	/// </summary>
	private async Task<bool> BackupFormulaBeforeDelete(string formulaName)
	{
		try
		{
			// 创建Deleted文件夹
			string deletedPath = Path.Combine(Environment.CurrentDirectory, "Deleted");
			if (!Directory.Exists(deletedPath))
			{
				Directory.CreateDirectory(deletedPath);
			}

			// 生成带时间戳的备份文件名
			string timestamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
			string backupFileName = $"{formulaName}_{timestamp}.json";
			string backupFilePath = Path.Combine(deletedPath, backupFileName);

			// 获取原配方文件路径
			string sourceFilePath = Path.Combine(FormulasPath, $"{formulaName}.json");

			// 如果源文件存在，复制到Deleted文件夹
			if (File.Exists(sourceFilePath))
			{
				File.Copy(sourceFilePath, backupFilePath, overwrite: true);
				_logger.Info($"配方已备份: {backupFilePath}");
				return true;
			}

			_logger.Warn($"源配方文件不存在: {sourceFilePath}");
			return true; // 即使源文件不存在也继续删除
		}
		catch (Exception ex)
		{
			_logger.Error(ex, $"备份配方失败: {ex.Message}");
			return false;
		}
	}

	/// <summary>
	/// 重命名配方命令
	/// </summary>
	[RelayCommand]
	public async Task RenameFormula()
	{
		if (SelectedFormulaName == null || Formula == null)
		{
			await MessageBox.ShowAsync("请先选择要重命名的配方！");
			return;
		}

		try
		{
			// 创建重命名对话框ViewModel
			var viewModel = new RenameFormulaDialogViewModel();
			viewModel.SetInitialValue(SelectedFormulaName);
			
			// 配置验证器：检查新名称是否已存在（排除当前名称）
			viewModel.ConfigureValidation(name => 
				_formulaService.Exists(name) && !name.Equals(SelectedFormulaName, StringComparison.OrdinalIgnoreCase));

			// 配置对话框选项
			var options = new DialogOptions
			{
				Title = "重命名配方",
				ShowInTaskBar = true,
				IsCloseButtonVisible = false,
				StartupLocation = WindowStartupLocation.CenterScreen,
				CanDragMove = true,
				CanResize = false,
			};

			// 显示对话框
			await Dialog.ShowCustomModal<RenameFormulaDialog, RenameFormulaDialogViewModel, object>(
				viewModel,
				options: options);

			// 如果用户确认了重命名
			if (viewModel.IsOK)
			{
				var newName = viewModel.NewFormulaName;

				// 调用FormulaService重命名配方
				var renameResult = _formulaService.Rename(SelectedFormulaName, newName);
				if (renameResult.IsError())
				{
					await MessageBox.ShowAsync(renameResult.Message ?? "重命名失败", "错误");
					return;
				}

				// 同步配方内部的Name属性
				SyncFormulaNames(Formula, newName);

				// 保存配方
				var saveResult = _formulaService.Save(Formula, newName);
				if (saveResult.IsError())
				{
					await MessageBox.ShowAsync(saveResult.Message ?? "保存失败", "错误");
					return;
				}

				// 更新选中的配方名称
				SelectedFormulaName = newName;

				MainWindow.ShowNotification($"配方已重命名为 '{newName}'", NotificationType.Success);
			}
		}
		catch (Exception ex)
		{
			MainWindow.ShowNotification("重命名配方异常", NotificationType.Error);
			_logger.Error(ex, $"重命名配方异常: {ex.Message}");
		}
	}

	/// <summary>
	/// 同步配方内部的Name属性
	/// </summary>
	private void SyncFormulaNames(Formula formula, string newName)
	{
		formula.SyncNames(newName);
	}
}