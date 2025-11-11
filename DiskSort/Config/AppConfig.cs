using AppZC.MgnDu.Core.Devices;
using AppZC.MgnDu.Core.Models.Cfg;

namespace DiskSortMachine.APP.Config;

public class AppConfig: OPStationAppConfigBase
{
	public required SerialPortCodeScannerConfig CodeScanner { get; set; }
	public  required KeyenceMarkPrinterConfig MarkPrinter { get; set; }
	
	public string UrlBase { get; set; } = "http://10.32.44.33:8088";
	public MesConfig MesConfig { get; set; } = new MesConfig();
	public override string OPName { get; set; } = "OP110";
}