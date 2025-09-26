using SqlSugar;

namespace AppZC.MgnDu.Core.Models;



[SugarTable]
public class KeyValueStorageItem
{
	[SugarColumn(IsPrimaryKey = true, IsNullable = false, Length = 255, DefaultValue = "")]
	public string GroupName { get; set; }

	[SugarColumn(IsPrimaryKey = true, Length = 255)]
	public string Name { get; set; }

	[SugarColumn(IsNullable = true, Length = 102400)]
	public string? Value { get; set; }

	[SugarColumn(IsNullable = true)] public string? Comment { get; set; }

	[SugarColumn(DefaultValue = "0")] public int Status { get; set; }

	public DateTime UpdateTime { get; set; }
}