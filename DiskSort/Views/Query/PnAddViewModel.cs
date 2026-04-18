using System.Collections.ObjectModel;
using System.Linq.Expressions;
using AppZC.MgnDu.Core.Extensions;
using AppZC.MgnDu.Core.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CurveCollect.APP.Models;
using CurveCollect.APP.Serives;
using DiskSortMachine.APP.Models;
using DiskSortMachine.APP.Services;
using DiskSortMachine.APP.Views.Dialogs;
using INET.Tools;
using Irihi.Avalonia.Shared.Contracts;
using ZC;

namespace DiskSortMachine.APP.Views.Query;

public partial class PnAddViewModel : ViewModelBase, IDialogContext
{
	[ObservableProperty] private string _name="";
	
	[ObservableProperty] private string _pn="";

	[ObservableProperty]
	private ObservableCollection<string> formulaNames=[];
	
	private readonly FormulaService<Formula>  _formulaService;
	private readonly PnDbService _dbService;
	
	private readonly AppLogger _logger;
	
	public bool IsAddOK{get;set;}=false;
	public PnAddViewModel()
	{
		formulaNames.Add("测试");
	}
	
	public PnAddViewModel(
		AppLogger logger,
		FormulaService<Formula> formulaService,
		PnDbService pnDbService)
	{
		_logger = logger;
		_dbService = pnDbService;
		_formulaService = formulaService;
		FormulaNames = formulaService.FormulaNames;
	}
	
	[RelayCommand]
	public void Refresh()
	{
		_formulaService.LoadAll();
		FormulaNames = _formulaService.FormulaNames;
	}

	[RelayCommand]
	private async Task Ok()
	{
		Pn = Pn.Replace(" ", "");

		if (string.IsNullOrEmpty(Pn))
		{
			await MessageDialogExtensions.ShowErrorAsync("PN未输入");
			return;
		}
		if (string.IsNullOrEmpty(Name))
		{
			await MessageDialogExtensions.ShowErrorAsync("配方未输入");
			return;
		}
		
		Expression<Func<PnData, bool>> predicate = r => true;
                
		// 报警信息模糊搜索
		if (!string.IsNullOrWhiteSpace(Pn))
		{
			predicate = predicate.AndAlso(r => r.Pn.Equals(Pn));
		}

		var row = await _dbService.GetRecordsAsync(predicate);

		if (row.Any())
		{
			_logger.Error($"当前PN已经存在:配方[{row.FirstOrDefault()?.Formula}]");
			return;
		}

		var pnData = new PnData();
		pnData.Pn = Pn;
		pnData.Formula = Name;
		var result = await _dbService.SaveRecordAsync(pnData);
		if (result.IsError())
		{
			//
			_logger.Error("保存PN失败"+result.Message);
			return;
		}
		_logger.Info($"料号:[{Pn}] 配方:[{Name}] 创建成功");
		IsAddOK = true;
		Close();
	}
	[RelayCommand]
	public void Cancel()
	{
		Pn="";
		Close();
	}

	public void Close()
	{
		Pn = Pn.Replace(" ", "");
		RequestClose?.Invoke(this, null);
	}

	public event EventHandler<object?>? RequestClose;
}