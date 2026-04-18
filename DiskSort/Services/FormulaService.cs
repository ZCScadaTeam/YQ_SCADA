using System.Collections.ObjectModel;
using CurveCollect.APP.Models;
using ZC;
using ZC.Config;

namespace CurveCollect.APP.Serives;

public class FormulaServiceCache
{
	public IConfig? Formula { get; set; }
	public DateTime WriteTime { get; set; }
	public long Size { get; set; }
}
public class FormulaService<TFormula> where TFormula : class, IConfig, new()
{
	public ObservableCollection<string> FormulaNames { get; } = new();
	
	public ObservableCollection<short> FormulaIds { get; } = new();
	
	private readonly IConfigManager _configManager;
	public string BasePath { get; set; } = $"{Environment.CurrentDirectory}/Assets/Formulas";

	public FormulaService(IConfigManager configManager)
	{
		_configManager = configManager;
		LoadAll();
	}
	
	public Dictionary<string, FormulaServiceCache> Caches { get; set; } = [];

	public Result<TFormula> Get(string key, bool useCache = true)
	{
		var fileName = key.EndsWith(".json", StringComparison.OrdinalIgnoreCase)
			? key
			: $"{key}.json";
		
		var fullPath = $"{BasePath}/{fileName}";
		var fileInfo = new FileInfo(fullPath);
		if (fileInfo.Exists == false)
		{
			return Result.Err($"Formula File:[{fullPath}] not found");
			throw new FileNotFoundException($"Formula File:[{fullPath}] not found");
			/*var formula = new TFormula();
			Result saveResult = _configManager.SaveConfig(formula,fullPath);
			return new Result<TFormula>(formula);*/
		}
		
		// ✅ 如果不使用缓存，直接加载
		if (!useCache)
		{
			return _configManager.LoadConfig<TFormula>(fullPath);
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

	/// <summary>
	/// 清除指定配方的缓存
	/// </summary>
	public void ClearCache(string key)
	{
		var fileName = key.EndsWith(".json", StringComparison.OrdinalIgnoreCase)
			? key
			: $"{key}.json";
		
		var fullPath = $"{BasePath}/{fileName}";
		if (Caches.ContainsKey(fullPath))
		{
			Caches.Remove(fullPath);
		}
	}

	/// <summary>
	/// 清除所有缓存
	/// </summary>
	public void ClearAllCaches()
	{
		Caches.Clear();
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
		
		var result = _configManager.SaveConfig(formula);
		
		// ✅ 保存后清除缓存，确保下次加载时从磁盘重新读取
		if (result.IsOk() && context.SavePath != null)
		{
			var fullPath = context.SavePath;
			if (Caches.ContainsKey(fullPath))
			{
				Caches.Remove(fullPath);
			}
		}
		
		return result;
	}
	
	public Result SaveAs(TFormula formula,string path)
	{
		var result = _configManager.SaveConfig(formula,path);
		
		// ✅ 保存后清除缓存
		if (result.IsOk() && Caches.ContainsKey(path))
		{
			Caches.Remove(path);
		}
		
		return result;
	}
	
	public Result SaveAsName(TFormula formula,string key)
	{
		var fileName = key.EndsWith(".json", StringComparison.OrdinalIgnoreCase)
			? key
			: $"{key}.json";
		var fullPath = $"{BasePath}/{fileName}";
		var result = _configManager.SaveConfig(formula,fullPath);
		
		// ✅ 保存后清除缓存
		if (result.IsOk() && Caches.ContainsKey(fullPath))
		{
			Caches.Remove(fullPath);
		}
		
		return result;
	}

	/// <summary>
	/// 删除配方文件
	/// </summary>
	/// <param name="formulaName">配方名称</param>
	/// <returns>操作结果</returns>
	public Result Delete(string formulaName)
	{
		try
		{
			var fileName = formulaName.EndsWith(".json", StringComparison.OrdinalIgnoreCase)
				? formulaName
				: $"{formulaName}.json";
			
			var fullPath = $"{BasePath}/{fileName}";
			var fileInfo = new FileInfo(fullPath);
			
			if (!fileInfo.Exists)
			{
				return Result.Err($"配方文件不存在: {fullPath}");
			}

			// 删除文件
			fileInfo.Delete();
			
			// 清除缓存
			if (Caches.ContainsKey(fullPath))
			{
				Caches.Remove(fullPath);
			}
			
			// 从列表中移除
			FormulaNames.Remove(formulaName);
			
			return Result.OK;
		}
		catch (Exception ex)
		{
			return Result.Err($"删除配方失败: {ex.Message}");
		}
	}

	/// <summary>
	/// 重命名配方
	/// </summary>
	/// <param name="oldName">旧配方名称</param>
	/// <param name="newName">新配方名称</param>
	/// <returns>操作结果</returns>
	public Result Rename(string oldName, string newName)
	{
		try
		{
			// 验证新名称
			if (string.IsNullOrWhiteSpace(newName))
			{
				return Result.Err("新配方名称不能为空");
			}

			if (newName.Equals(oldName, StringComparison.OrdinalIgnoreCase))
			{
				return Result.Err("新名称与旧名称相同");
			}

			if (Exists(newName))
			{
				return Result.Err($"配方名称已存在: {newName}");
			}

			// 获取旧文件路径
			var oldFileName = oldName.EndsWith(".json", StringComparison.OrdinalIgnoreCase)
				? oldName
				: $"{oldName}.json";
			var oldFullPath = $"{BasePath}/{oldFileName}";
			var oldFileInfo = new FileInfo(oldFullPath);

			if (!oldFileInfo.Exists)
			{
				return Result.Err($"原配方文件不存在: {oldFullPath}");
			}

			// 加载旧配方
			var loadResult = Get(oldName);
			if (!loadResult.IsOk())
			{
				return Result.Err($"加载配方失败: {loadResult.Message}");
			}

			var formula = loadResult.Value;
			if (formula == null)
			{
				return Result.Err("配方数据为空");
			}

			// 更新配方内部的所有Name属性
			if (formula is Formula f)
			{
				f.SyncNames(newName);
			}

			// 获取新文件路径
			var newFileName = newName.EndsWith(".json", StringComparison.OrdinalIgnoreCase)
				? newName
				: $"{newName}.json";
			var newFullPath = $"{BasePath}/{newFileName}";

			// 保存到新路径
			var saveResult = _configManager.SaveConfig(formula, newFullPath);
			if (!saveResult.IsOk())
			{
				return Result.Err($"保存配方失败: {saveResult.Message}");
			}

			// 删除旧文件
			try
			{
				oldFileInfo.Delete();
			}
			catch (Exception ex)
			{
				return Result.Err($"删除旧文件失败: {ex.Message}");
			}

			// 更新缓存
			if (Caches.TryGetValue(oldFullPath, out var cache))
			{
				Caches.Remove(oldFullPath);
				Caches[newFullPath] = cache;
			}

			// 更新列表
			var index = FormulaNames.IndexOf(oldName);
			if (index >= 0)
			{
				FormulaNames[index] = newName;
			}

			return Result.OK;
		}
		catch (Exception ex)
		{
			return Result.Err($"重命名配方失败: {ex.Message}");
		}
	}

	/// <summary>
	/// 检查配方是否存在
	/// </summary>
	/// <param name="formulaName">配方名称</param>
	/// <returns>是否存在</returns>
	public bool Exists(string formulaName)
	{
		var fileName = formulaName.EndsWith(".json", StringComparison.OrdinalIgnoreCase)
			? formulaName
			: $"{formulaName}.json";
		
		var fullPath = $"{BasePath}/{fileName}";
		return File.Exists(fullPath);
	}

	/// <summary>
	/// 通过ID查找配方名称
	/// </summary>
	/// <param name="formulaId">配方ID（Formula.ID属性）</param>
	/// <returns>配方名称，如果不存在则返回null</returns>
	public string? GetFormulaNameById(short formulaId)
	{
		try
		{
			// 遍历所有配方文件，查找具有指定ID的配方
			foreach (var formulaName in FormulaNames)
			{
				var result = Get(formulaName);
				if (result.IsOk() && result.Value is Formula formula && formula.ID == formulaId)
				{
					return formulaName;
				}
			}
			return null;
		}
		catch (Exception ex)
		{
			return null;
		}
	}

	/// <summary>
	/// 通过ID获取配方
	/// </summary>
	/// <param name="formulaId">配方ID（Formula.ID属性）</param>
	/// <returns>配方结果</returns>
	public Result<TFormula> GetById(short formulaId)
	{
		var formulaName = GetFormulaNameById(formulaId);
		if (formulaName == null)
		{
			return Result.Err($"配方ID不存在: {formulaId}");
		}
		return Get(formulaName);
	}
}