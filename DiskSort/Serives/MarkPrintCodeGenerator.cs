using AppZC.MgnDu.Core.Models;
using AppZC.MgnDu.Core.Tools.TextTemplate;
using ZC;
using PrintRecipe = DiskSortMachine.APP.Models.PrintRecipe;

namespace AppZC.MgnDu.Core.Services;

public class MarkPrintCodeGenerator
{
	public PrintRecipe? Formula { get; set; }
	public  Dictionary<string,TextTemplate> Templates { get; set; } = new();
	public Dictionary<string, object?> Variables { get; set; } = [];
	public KeyValueStorage? KeyValueStorage { get; set; }

	public int Serial { get; set; } = -1;
	
	
	public Result<int> SetSerial()
	{
			if (Formula is null)
				return Result.Err("配方为空！");
			Variables.TryGetValue("生产日期", out var dateTime);
			dateTime ??= DateTime.Now.ToString("yyyyMMdd");

			string name = Formula.Name;//产品名称
			var serialNumberUpdateTimeKey = $"{Formula.序列号绑定变量名}_[{dateTime}]";
			if (KeyValueStorage is null)
				return Result.Err("KVS is null");
			var serialNumberResult = KeyValueStorage.GetValue<int>(serialNumberUpdateTimeKey);
			if (serialNumberResult.IsError())
			{
				if (serialNumberResult.Code != -2)
					return Result.Err("序列号获取失败！");
				serialNumberResult = Result.Ok(Formula.序列号重置初始值);
			}
			var serialNumber = serialNumberResult.Value;
		
			serialNumber++;
			Serial = serialNumber;
			Variables["序列号"] = serialNumber.ToString().PadLeft(Formula.序列号长度, '0');
			return Result.Ok(serialNumber);
	}

	public Result<Result<string>> Generate(string templateName)
	{
		var result =Templates[templateName].Build(Variables);
		if (result.IsError())
		{
		   return Result.Err(result.Code);
		}
		return result;
	}

	public Result<string> UpdateSerialToDB()
	{
		Variables.TryGetValue("生产日期", out var dateTime);
		dateTime ??= DateTime.Now.ToString("yyyyMMdd");
		var serialNumberUpdateTimeKey = $"{Formula.序列号绑定变量名}_[{dateTime}]";
		KeyValueStorage.Set(serialNumberUpdateTimeKey, Serial);
		return Result.OK;
	}
}

public class DateTimeMapTable
{
	public string FilePath { get; private set; } = string.Empty;
	public Dictionary<int, string> Year { get; set; } = [];
	public Dictionary<int, string> Month { get; set; } = [];
	public Dictionary<int, string> Day { get; set; } = [];

	public Result Load(string filePath)
	{
		var content = File.ReadAllText(filePath);
		var lineId = 1;
		Year.Clear();
		Month.Clear();
		Day.Clear();
		foreach (var line in content.Split("\r\n").Skip(1))
		{
			lineId++;
			var columns = line.Split(',');
			if (columns.Length >= 2 && false == string.IsNullOrWhiteSpace(columns[1]))
			{
				if (false == int.TryParse(columns[0], out var val))
					return Result.Err($"年份解析错误 {lineId}");
				Year[val] = columns[1];
			}

			if (columns.Length >= 4 && false == string.IsNullOrWhiteSpace(columns[2]))
			{
				if (false == int.TryParse(columns[2], out var val))
					return Result.Err($"月份解析错误 {lineId}");
				Month[val] = columns[3];
			}

			if (columns.Length >= 6 && false == string.IsNullOrWhiteSpace(columns[4]))
			{
				if (false == int.TryParse(columns[4], out var val))
					return Result.Err($"月份解析错误 {lineId}");
				Day[val] = columns[5];
			}
		}

		return Result.OK;
	}
}