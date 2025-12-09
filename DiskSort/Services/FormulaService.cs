using System.Collections.ObjectModel;
using ZC;
using ZC.Config;

namespace DiskSortMachine.APP.Services;

public class FormulaServiceCache
{
	public IConfig? Formula { get; set; }
	public DateTime WriteTime { get; set; }
	public long Size { get; set; }
}
public class FormulaService<TFormula> where TFormula : class, IConfig, new()
{
	public ObservableCollection<string> FormulaNames { get; } = new();
	
	private readonly IConfigManager _configManager;
	public string BasePath { get; set; } = $"{Environment.CurrentDirectory}/Assets/Formulas";
	
	public event Action<TFormula>? FormulaUpdated;
	

	public FormulaService(IConfigManager configManager)
	{
		_configManager = configManager;
		LoadAll();
	}
	
	public Dictionary<string, FormulaServiceCache> Caches { get; set; } = [];

	public Result<TFormula> Get(string key)
	{
		var fileName = key.EndsWith(".json", StringComparison.OrdinalIgnoreCase)
			? key
			: $"{key}.json";
		
		var fullPath = $"{BasePath}/{fileName}";
		var fileInfo = new FileInfo(fullPath);
		if (fileInfo.Exists == false)
		{
			throw new Exception($"Formula File:[{fullPath}] not found");
			/*var formula = new TFormula();
			Result saveResult = _configManager.SaveConfig(formula,fullPath);
			return new Result<TFormula>(formula);*/
		}
		if (Caches.TryGetValue(fullPath, out var cache) 
		    && cache.WriteTime == fileInfo.LastWriteTime 
		    && cache.Size == fileInfo.Length 
		    &&  cache.Formula is TFormula result)
			return result;
		var ret = _configManager.LoadConfig<TFormula>(fullPath);
		if (ret.IsOk())
		{
			cache??=new FormulaServiceCache();
			cache.WriteTime = fileInfo.LastWriteTime;
			cache.Size = fileInfo.Length;
			cache.Formula = ret.Value;
			Caches[fullPath] = cache;
		}
		return ret;
	}

	public Result LoadAll()
	{
		FormulaNames.Clear();
		foreach (var file in Directory.GetFiles(BasePath, "*.json"))
		{
			Get(Path.GetFileName(file));
			var name = Path.GetFileNameWithoutExtension(file);
			FormulaNames.Add(name);
		}
		return new Result();
	}

	public Result Save(TFormula formula,string filePath="")
	{
		var context = formula.AccessConfigContext();
		if (context == null)
		{
			context = new JsonConfigContext();
			formula.AccessConfigContext(context, true);
		}

		if (filePath!="")
		{
			filePath+=".json";
			context.SavePath = filePath;
		}
		FormulaUpdated?.Invoke(formula);
		return _configManager.SaveConfig(formula);
	}
	
	public Result Remove(TFormula formula,string filePath="")
	{
		try
		{
			var context = formula.AccessConfigContext();
			if (context == null)
			{
				context = new JsonConfigContext();
				formula.AccessConfigContext(context, true);
			}

			if (filePath!="")
			{
				filePath+=".json";
				context.SavePath = filePath;
			}

			if (File.Exists(context.SavePath))
			{
				File.Delete(context.SavePath);
			}
			return Result.OK;
		}
		catch (Exception e)
		{
		   return Result.Err(e.Message);
		}
	}
	
	public Result SaveAs(TFormula formula,string path)
	{
		return _configManager.SaveConfig(formula,path);
	}
	
	public Result SaveAsName(TFormula formula,string key)
	{
		var fileName = key.EndsWith(".json", StringComparison.OrdinalIgnoreCase)
			? key
			: $"{key}.json";
		var fullPath = $"{BasePath}/{fileName}";
		return _configManager.SaveConfig(formula,fullPath);
	}
}