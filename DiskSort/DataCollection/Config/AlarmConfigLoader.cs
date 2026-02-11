using DiskSort.DataCollection.Infrastructure;
using DiskSort.DataCollection.Models;
using INET.Tools;
using Scada.APP.DataCollection.Infrastructure;
using ZC.IOC;

namespace DiskSortMachine.APP.DataCollection.Config;

/// <summary>
/// 报警配置加载器
/// 从CSV文件加载报警地址配置
/// </summary>
public class AlarmConfigLoader
{
    private readonly AppLogger _logger;
    private readonly AddressParserFactory _parserFactory;
    private readonly string _configBasePath;
    private Dictionary<string, List<AlarmDefinition>> _cachedConfigs = new();
    private Dictionary<string, DateTime> _fileLastModified = new();

    public AlarmConfigLoader(
        [Inject(Name = "AlarmConfigLoader")] AppLogger logger,
        AddressParserFactory parserFactory)
    {
        _logger = logger;
        _parserFactory = parserFactory;
        _configBasePath = Path.Combine(Environment.CurrentDirectory, "Assets", "AlarmConfigs");

        // 确保配置目录存在
        if (!Directory.Exists(_configBasePath))
        {
            Directory.CreateDirectory(_configBasePath);
            _logger.Info($"创建报警配置目录: {_configBasePath}");
        }
    }

    /// <summary>
    /// 从CSV文件加载报警配置
    /// </summary>
    /// <param name="filePath">CSV文件路径（相对或绝对路径）</param>
    /// <param name="plcName">PLC名称</param>
    /// <param name="parserName">地址解析器名称（可选）</param>
    /// <param name="dbBlock">结构化解析器的DB块号（可选）</param>
    /// <param name="startOffset">结构化解析器的起始偏移（可选）</param>
    /// <returns>报警定义列表</returns>
    public async Task<List<AlarmDefinition>> LoadFromExcelAsync(
        string filePath, 
        string plcName, 
        string? parserName = null,
        int? dbBlock = null,
        int? startOffset = null)
    {
        return await Task.Run(() => LoadFromCsv(filePath, plcName, parserName, dbBlock, startOffset));
    }

    /// <summary>
    /// 从CSV文件加载报警配置（同步版本）
    /// </summary>
    public List<AlarmDefinition> LoadFromCsv(
        string filePath, 
        string plcName, 
        string? parserName = null,
        int? dbBlock = null,
        int? startOffset = null)
    {
        try
        {
            // 获取地址解析器
            var parser = _parserFactory.GetParser(parserName, dbBlock, startOffset);
            _logger.Info($"PLC {plcName} 使用地址解析器: {parser.Name} - {parser.Description}");
            // 处理相对路径
            var fullPath = Path.IsPathRooted(filePath)
                ? filePath
                : Path.Combine(_configBasePath, filePath);

            // 如果文件不存在，尝试添加.csv扩展名
            if (!File.Exists(fullPath))
            {
                var csvPath = Path.ChangeExtension(fullPath, ".csv");
                if (File.Exists(csvPath))
                {
                    fullPath = csvPath;
                }
                else
                {
                    _logger.Error($"报警配置文件不存在: {fullPath}");
                    return new List<AlarmDefinition>();
                }
            }

            _logger.Info($"开始加载报警配置: {fullPath}");

            var definitions = new List<AlarmDefinition>();
            var errors = new List<string>();

            // 读取CSV文件
            var lines = File.ReadAllLines(fullPath, System.Text.Encoding.UTF8);

            if (lines.Length == 0)
            {
                _logger.Error("CSV文件为空");
                return new List<AlarmDefinition>();
            }

            // 解析表头
            var headerLine = lines[0];
            var columnMap = ParseCsvHeaders(headerLine);

            if (!ValidateColumnMap(columnMap, out var validationError))
            {
                _logger.Error($"表头验证失败: {validationError}");
                return new List<AlarmDefinition>();
            }

            // 读取数据行
            for (int i = 1; i < lines.Length; i++)
            {
                var line = lines[i].Trim();

                // 跳过空行
                if (string.IsNullOrWhiteSpace(line))
                    continue;

                try
                {
                    var definition = ParseCsvRow(line, columnMap, plcName, i + 1, parser);
                    if (definition != null)
                    {
                        definitions.Add(definition);
                    }
                }
                catch (Exception ex)
                {
                    var error = $"行 {i + 1} 解析失败: {ex.Message}";
                    errors.Add(error);
                    _logger.Warn(error);
                }
            }

            _logger.Info($"报警配置加载完成: {definitions.Count} 条有效记录, {errors.Count} 条错误");

            if (errors.Count > 0)
            {
                _logger.Warn($"加载过程中的错误:\n{string.Join("\n", errors.Take(10))}");
            }

            // 缓存配置
            _cachedConfigs[plcName] = definitions;
            _fileLastModified[plcName] = File.GetLastWriteTime(fullPath);

            return definitions;
        }
        catch (Exception ex)
        {
            _logger.Error(ex, $"加载报警配置失败: {filePath}");
            return new List<AlarmDefinition>();
        }
    }

    /// <summary>
    /// 热重载配置
    /// </summary>
    public async Task<List<AlarmDefinition>> ReloadAsync(string filePath, string plcName)
    {
        _logger.Info($"热重载报警配置: {plcName}");

        // 清除缓存
        _cachedConfigs.Remove(plcName);
        _fileLastModified.Remove(plcName);

        return await LoadFromExcelAsync(filePath, plcName);
    }

    /// <summary>
    /// 检查配置文件是否已更新
    /// </summary>
    public bool IsConfigUpdated(string filePath, string plcName)
    {
        if (!_fileLastModified.ContainsKey(plcName))
            return true;

        var fullPath = Path.IsPathRooted(filePath)
            ? filePath
            : Path.Combine(_configBasePath, filePath);

        if (!File.Exists(fullPath))
            return false;

        var currentModified = File.GetLastWriteTime(fullPath);
        return currentModified > _fileLastModified[plcName];
    }

    /// <summary>
    /// 获取缓存的配置
    /// </summary>
    public List<AlarmDefinition>? GetCachedConfig(string plcName)
    {
        return _cachedConfigs.TryGetValue(plcName, out var config) ? config : null;
    }

    /// <summary>
    /// 验证配置
    /// </summary>
    public ValidationResult Validate(List<AlarmDefinition> definitions)
    {
        var errors = new List<string>();

        if (definitions == null || definitions.Count == 0)
        {
            errors.Add("报警定义列表为空");
            return new ValidationResult { IsValid = false, Errors = errors };
        }

        // 检查重复地址
        var duplicateAddresses = definitions
            .GroupBy(d => d.CustomAddress)
            .Where(g => g.Count() > 1)
            .Select(g => g.Key);

        foreach (var address in duplicateAddresses)
        {
            errors.Add($"地址重复: {address}");
        }

        // 检查必填字段
        foreach (var def in definitions)
        {
            if (string.IsNullOrWhiteSpace(def.CustomAddress))
                errors.Add($"行 {def.RowNumber}: 地址不能为空");

            if (string.IsNullOrWhiteSpace(def.Description))
                errors.Add($"行 {def.RowNumber}: 描述不能为空");

            if (def.ParsedAddress == null)
                errors.Add($"行 {def.RowNumber}: 地址解析失败 - {def.CustomAddress}");

            if (def.Level < 1 || def.Level > 3)
                errors.Add($"行 {def.RowNumber}: 报警级别无效 - {def.Level}");
        }

        return new ValidationResult
        {
            IsValid = errors.Count == 0,
            Errors = errors
        };
    }

    #region 私有辅助方法

    /// <summary>
    /// 解析CSV表头
    /// </summary>
    private Dictionary<string, int> ParseCsvHeaders(string headerLine)
    {
        var columnMap = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        var headers = SplitCsvLine(headerLine);

        for (int i = 0; i < headers.Length; i++)
        {
            var header = headers[i].Trim();

            // 地址列
            if (header.Contains("地址", StringComparison.OrdinalIgnoreCase) ||
                header.Contains("Address", StringComparison.OrdinalIgnoreCase))
            {
                columnMap["Address"] = i;
            }
            // 描述列
            else if (header.Contains("描述", StringComparison.OrdinalIgnoreCase) ||
                     header.Contains("Description", StringComparison.OrdinalIgnoreCase) ||
                     header.Contains("说明", StringComparison.OrdinalIgnoreCase))
            {
                columnMap["Description"] = i;
            }
            // 级别列
            else if (header.Contains("级别", StringComparison.OrdinalIgnoreCase) ||
                     header.Contains("Level", StringComparison.OrdinalIgnoreCase) ||
                     header.Contains("等级", StringComparison.OrdinalIgnoreCase))
            {
                columnMap["Level"] = i;
            }
            // 类别列
            else if (header.Contains("类别", StringComparison.OrdinalIgnoreCase) ||
                     header.Contains("Category", StringComparison.OrdinalIgnoreCase) ||
                     header.Contains("分类", StringComparison.OrdinalIgnoreCase))
            {
                columnMap["Category"] = i;
            }
            // 报警代码列
            else if (header.Contains("代码", StringComparison.OrdinalIgnoreCase) ||
                     header.Contains("Code", StringComparison.OrdinalIgnoreCase) ||
                     header.Contains("编码", StringComparison.OrdinalIgnoreCase))
            {
                columnMap["Code"] = i;
            }
            // MES报警ID列
            else if (header.Contains("alarmId", StringComparison.OrdinalIgnoreCase) ||
                     header.Contains("alarm_id", StringComparison.OrdinalIgnoreCase) ||
                     header.Contains("报警ID", StringComparison.OrdinalIgnoreCase))
            {
                columnMap["AlarmId"] = i;
            }
        }

        return columnMap;
    }

    /// <summary>
    /// 分割CSV行（处理引号内的逗号）
    /// </summary>
    private string[] SplitCsvLine(string line)
    {
        var result = new List<string>();
        var current = new System.Text.StringBuilder();
        bool inQuotes = false;

        for (int i = 0; i < line.Length; i++)
        {
            char c = line[i];

            if (c == '"')
            {
                inQuotes = !inQuotes;
            }
            else if (c == ',' && !inQuotes)
            {
                result.Add(current.ToString());
                current.Clear();
            }
            else
            {
                current.Append(c);
            }
        }

        result.Add(current.ToString());
        return result.ToArray();
    }

    /// <summary>
    /// 验证列映射
    /// </summary>
    private bool ValidateColumnMap(Dictionary<string, int> columnMap, out string error)
    {
        error = string.Empty;

        if (!columnMap.ContainsKey("Address"))
        {
            error = "未找到地址列";
            return false;
        }

        if (!columnMap.ContainsKey("Description"))
        {
            error = "未找到描述列";
            return false;
        }

        return true;
    }

    /// <summary>
    /// 解析CSV数据行
    /// </summary>
    private AlarmDefinition? ParseCsvRow(string line, Dictionary<string, int> columnMap, string plcName, int rowNum, IAddressParser parser)
    {
        var values = SplitCsvLine(line);

        // 读取地址
        var customAddress = values.Length > columnMap["Address"]
            ? values[columnMap["Address"]].Trim().Trim('"')
            : string.Empty;

        if (string.IsNullOrWhiteSpace(customAddress))
            return null;

        // 读取描述
        var description = values.Length > columnMap["Description"]
            ? values[columnMap["Description"]].Trim().Trim('"')
            : string.Empty;

        if (string.IsNullOrWhiteSpace(description))
            return null;

        // 使用指定的解析器解析地址
        SiemensAddress? parsedAddress = null;
        try
        {
            parsedAddress = parser.Parse(customAddress);
        }
        catch (Exception ex)
        {
            _logger.Warn($"行 {rowNum} 地址解析失败: {customAddress}, 错误: {ex.Message}");
            // 继续处理，但标记为解析失败
        }

        // 读取级别（可选，默认为2-警告）
        var level = 2;
        if (columnMap.ContainsKey("Level") && values.Length > columnMap["Level"])
        {
            var levelStr = values[columnMap["Level"]].Trim().Trim('"');
            if (!string.IsNullOrWhiteSpace(levelStr))
            {
                if (int.TryParse(levelStr, out var parsedLevel))
                {
                    level = parsedLevel;
                }
                else
                {
                    // 尝试文本映射
                    level = levelStr.ToLower() switch
                    {
                        "严重" or "critical" or "高" or "high" => 1,
                        "警告" or "warning" or "中" or "medium" => 2,
                        "提示" or "info" or "低" or "low" => 3,
                        _ => 2
                    };
                }
            }
        }

        // 读取类别（可选）
        var category = string.Empty;
        if (columnMap.ContainsKey("Category") && values.Length > columnMap["Category"])
        {
            category = values[columnMap["Category"]].Trim().Trim('"');
        }

        // 读取报警代码（可选，如果没有提供则使用地址作为代码）
        string alarmCode = customAddress; // 默认使用地址
        if (columnMap.ContainsKey("Code") && values.Length > columnMap["Code"])
        {
            var code = values[columnMap["Code"]].Trim().Trim('"');
            if (!string.IsNullOrWhiteSpace(code))
            {
                alarmCode = code;
            }
        }

        // 读取MES报警ID（可选，如果没有提供则使用描述）
        string alarmId = description; // 默认使用描述
        if (columnMap.ContainsKey("AlarmId") && values.Length > columnMap["AlarmId"])
        {
            var id = values[columnMap["AlarmId"]].Trim().Trim('"');
            if (!string.IsNullOrWhiteSpace(id))
            {
                alarmId = id;
            }
        }

        return new AlarmDefinition
        {
            CustomAddress = customAddress,
            ParsedAddress = parsedAddress,
            Description = description,
            Level = level,
            Category = category,
            AlarmCode = alarmCode,
            AlarmId = alarmId,
            PlcName = plcName,
            RowNumber = rowNum
        };
    }

    #endregion

    /// <summary>
    /// 获取所有已加载的报警定义
    /// </summary>
    public List<AlarmDefinition> GetAllAlarmDefinitions()
    {
        var allDefinitions = new List<AlarmDefinition>();

        foreach (var kvp in _cachedConfigs)
        {
            allDefinitions.AddRange(kvp.Value);
        }

        return allDefinitions;
    }
}
