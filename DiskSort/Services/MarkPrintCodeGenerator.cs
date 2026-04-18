using AppZC.MgnDu.Core.Models;
using AppZC.MgnDu.Core.Services;
using AppZC.MgnDu.Core.Tools.TextTemplate;
using CurveCollect.APP.Models;
using DiskSortMachine.APP.Models;
using INET.Tools;
using Microsoft.IdentityModel.Tokens;
using ZC;
using ZC.IOC;

namespace CurveCollect.APP.Serives;

public class MarkPrintCodeGenerator
{
	private readonly AppLogger _logger;
	public PrintRecipe? Formula { get; set; }
	public  Dictionary<string,TextTemplate> Templates { get; set; } = new();
	public Dictionary<string, object?> Variables { get; set; } = [];
	public KeyValueStorage? KeyValueStorage { get; set; }

	public int Serial { get; set; } = -1;

	public MarkPrintCodeGenerator(
		[Inject(Name = "@MarkPrintCodeGenerator")] AppLogger logger,
		KeyValueStorage? keyValueStorage = null)
	{
		KeyValueStorage = keyValueStorage;
		_logger=logger;
	}

	public MarkPrintCodeGenerator()
	{
		
	}


	private Result<int> TryGetSerialNumber()
	{
		if (Formula is null)
			return Result.Err("配方为空！");

		if (KeyValueStorage is null)
			return Result.Err("KVS is null");

		var key = $"{Formula.序列号绑定变量名}_[{GetResetKey()}]";
		var result = KeyValueStorage.GetValue<int>(key);

		if (result.IsError())
		{
			if (result.Code != -2)
				return Result.Err("序列号获取失败！");
			return Result.Ok(Formula.序列号重置初始值);
		}

		if (Formula.序列号重置初始值>result)
		{
			_logger.Info($"序列号过小被重置:重置值:{Formula.序列号重置初始值}");
			result = Formula.序列号重置初始值-1;
		}

		return result;
	}
	
	public Result<int> GetSerial()
	{
		var result = TryGetSerialNumber();
		if (result.IsError())
			return result;

		var serial = result.Value;
		Serial = serial;
		Variables["序列号"] = serial.ToString().PadLeft(Formula.序列号长度, '0');
		return Result.Ok(serial);
	}

	public Result<int> SetSerial()
	{
		var result = TryGetSerialNumber();
		if (result.IsError())
			return result;

		var serial = result.Value + 1;
		Serial = serial;
		Variables["序列号"] = serial.ToString().PadLeft(Formula.序列号长度, '0');
		return Result.Ok(serial);
	}
	
	public Result<int> ChangeSerial(int serialNumber)
	{
		if (Formula is null)
			return Result.Err("配方为空！");

		if (KeyValueStorage is null)
			return Result.Err("KVS is null");

		var key = $"{Formula.序列号绑定变量名}_[{GetResetKey()}]";
		var result = KeyValueStorage.GetValue<int>(key);

		if (result.IsError())
		{
			if (result.Code != -2)
				return Result.Err("序列号获取失败！"); 
		}

		if (Formula.序列号重置初始值>serialNumber)
		{
			_logger.Error($"设置序列号小于最小值:[{Formula.序列号重置初始值}]");
			return Result.Err($"[设置序列号小于最小值:{Formula.序列号重置初始值}]"); 
		}
		
		var serial = serialNumber;
		Serial = serial;
		Variables["序列号"] = serial.ToString().PadLeft(Formula.序列号长度, '0');
		UpdateSerialToDB();
		return Result.Ok(serial);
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

	private string GetResetKey()
	{
		if (string.IsNullOrEmpty(Formula.序列号重置变量))
			return "";

		switch (Formula.序列号重置变量)
		{
			case "长期":
				return "Long";
			case "每日":
				return DateTime.Now.ToString("yyyyMMdd");
			case "每月":
				return DateTime.Now.ToString("yyyyMM");
			case "每年":
				return DateTime.Now.ToString("yyyy");
            case "班次":
            				return $"{PrintService.GetShiftType(DateTime.Now)}_{DateTime.Now.ToString("yyyyMMdd")}";
		}

		return "";
	}


	public Result<string> UpdateSerialToDB()
	{
		var serialNumberUpdateTimeKey = $"{Formula.序列号绑定变量名}_[{GetResetKey()}]";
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