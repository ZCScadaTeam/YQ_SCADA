using AppZC.MgnDu.Core.Models.Plc;
using DiskSortMachine.APP.Config;
using DiskSortMachine.APP.Views;
using DiskSortMachine.APP.Views.Curves.CustomCtrl;
using DiskSortMachine.APP.Services.Base;
using DiskSortMachine.APP.Services.MianService.Base;
using INET.Tools;
using ZC.IOC;
using PlcSignalViewModel = DiskSortMachine.APP.Views.PLCIO.PlcSignalViewModel;

namespace DiskSortMachine.APP.Services.MianService;

/// <summary>
/// 四头PLC IO服务
/// </summary>
[RegisterToIOC(LifetimeType.Singleton)]
public class PlcIoService : BasePlcIOService
{
	private readonly MainPlcService _mainPlcService;
	
	public PlcIoService(
		[Inject(Name = "@PlcIOService")] AppLogger logger,
		LogViewModel logViewModel,
		MainPlcService mainPlcService,
		PlcSignalViewModel plcSignalViewModel,
		AppConfig appConfig) : base(logger, logViewModel, mainPlcService, plcSignalViewModel, appConfig)
	{
		_mainPlcService = mainPlcService;
	}
	
	protected override async Task ProcessPlcData()
	{
		var plcData = _mainPlcService.Data;
		await _plcSignalViewModel.LoadFromAsync(plcData);
	}
} 