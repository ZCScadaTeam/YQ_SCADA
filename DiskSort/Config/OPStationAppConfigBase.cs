using SqlSugar;
using ZC.Config;


namespace AppZC.MgnDu.Core.Models.Cfg;
public abstract class OPStationAppConfigBase : ConfigBase, IAppConfigBase
{
	public abstract string OPName { get; set; }

	public required string PlcAddress { get; set; }
	public int PlcPort { get; set; } = 102;
	
	/// <summary>
	/// PLC类型：SiemensS7、ModbusTcp、OmronFinsUdp、MelsecMc等
	/// 默认为ModbusTcp以保持向后兼容
	/// </summary>
	public string? PlcType { get; set; } = "ModbusTcp";
	
	public byte StationNum { get; set; } = 1;
	public int PlcReceiveTimeout { get; set; } = 1000;
	public int PlcErrorSleepTimeMs { get; set; } = 1000;
	
	public int PlcDisConnectSleepTimeMs { get; set; } = 5000;
	public int PlcCycleTime { get; set; } = 500;

	public string DbConnectionString { get; set; } = @"Data Source=00DB/SortDisk.db";

	public DbType DbType { get; set; } = DbType.Sqlite;
	public bool EnableSqlLog { get; set; } = true;
}

public interface IAppConfigBase
{
	public string DbConnectionString { get; }
	public DbType DbType { get; }
	public bool EnableSqlLog { get; }
}