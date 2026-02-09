using ClosedXML.Excel;
using DiskSort.DataCollection.Infrastructure;
using DiskSort.DataCollection.Models;
using INET.Tools;
using ZC.IOC;

namespace DiskSortMachine.APP.DataCollection.Config;

/// <summary>
/// 报警配置加载器
/// 从Excel文件加载报警地址配置
/// </summary>
public class AlarmConfigLoader
{
    private readonly AppLogger _logger;
    private readonly string _configBasePath;
    private Dictionary<string, List<AlarmDefinition>> _cachedConfigs = new();
    private Dictionary<string, DateTime> _fileLastModified = new();

    public AlarmConfigLoader(
        [Inject(Name = "AlarmConfigLoader")] AppLogger logger)
    {
        _logger = logger;
        _configBasePath = Path.Combine(Environment.CurrentDirectory, "Assets", "AlarmConfigs");
        
        // 确保配置目录存在
        if (!Directory.Exists(_configBasePath))
        {
            Directory.CreateDirectory(_configBasePath);
            _logger.Info($"创建报警配置目录: {_configBasePath}");
        }
    }

    /// <summary>
    /// 从Excel文件加载报警配置
    /// </summary>
    /// <param name="filePath">Excel文件路径（相对或绝对路径）</param>
    /// <param name="plcName">PLC名称</param>
    /// <returns>报警定义列表</returns>
    public async Task<List<AlarmDefinition>> LoadFromExcelAsync(string filePath, string plcName)
    {
        return await Task.Run(() => LoadFromExcel(filePath, plcName));
    }

    /// <summary>
    /// 从Excel文件加载报警配置（同步版本）
    /// </summary>
    public List<AlarmDefinition> LoadFromExcel(string filePath, string plcName)
    {
        try
        {
            // 处理相对路径
            var fullPath = Path.IsPathRooted(filePath) 
                ? filePath 
                : Path.Combine(_configBasePath, filePath);

            if (!File.Exists(fullPath))
            {
                _logger.Error($"报警配置文件不存在: {fullPath}");
                return new List<AlarmDefinition>();
            }

            _logger.Info($"开始加载报警配置: {fullPath}");

            var definitions = new List<AlarmDefinition>();
            var errors = new List<string>();

            using (var workbook = new XLWorkbook(fullPath))
            {
                // 获取第一个工作表
                var worksheet = workbook.Worksheet(1);
                
                // 查找表头行
                var headerRow = FindHeaderRow(worksheet);
                if (headerRow == null)
                {
                    _logger.Error($"未找到有效的表头行，期望包含: 地址/Address, 描述/Description");
                    return new List<AlarmDefinition>();
                }

                // 解析列索引
                var columnMap = ParseColumnHeaders(headerRow);
                if (!ValidateColumnMap(columnMap, out var validationError))
                {
                    _logger.Error($"表头验证失败: {validationError}");
                    return new List<AlarmDefinition>();
                }

                // 读取数据行
                var lastRow = worksheet.LastRowUsed()?.RowNumber() ?? 0;
                for (int rowNum = headerRow.RowNumber() + 1; rowNum <= lastRow; rowNum++)
                {
                    var row = worksheet.Row(rowNum);
                    
                    // 跳过空行
                    if (row.IsEmpty())
                        continue;

                    try
                    {
                        var definition = ParseRow(row, columnMap, plcName, rowNum);
                        if (definition != null)
                        {
                            definitions.Add(definition);
                        }
                    }
                    catch (Exception ex)
                    {
                        var error = $"行 {rowNum} 解析失败: {ex.Message}";
                        errors.Add(error);
                        _logger.Warn(error);
                    }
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
    /// 查找表头行
    /// </summary>
    private IXLRow? FindHeaderRow(IXLWorksheet worksheet)
    {
        // 在前10行中查找包含"地址"或"Address"的行
        for (int i = 1; i <= Math.Min(10, worksheet.LastRowUsed()?.RowNumber() ?? 0); i++)
        {
            var row = worksheet.Row(i);
            var cellValues = row.CellsUsed().Select(c => c.GetString().Trim()).ToList();
            
            if (cellValues.Any(v => 
                v.Contains("地址", StringComparison.OrdinalIgnoreCase) || 
                v.Contains("Address", StringComparison.OrdinalIgnoreCase)))
            {
                return row;
            }
        }

        return null;
    }

    /// <summary>
    /// 解析列标题
    /// </summary>
    private Dictionary<string, int> ParseColumnHeaders(IXLRow headerRow)
    {
        var columnMap = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

        foreach (var cell in headerRow.CellsUsed())
        {
            var header = cell.GetString().Trim();
            var columnIndex = cell.Address.ColumnNumber;

            // 地址列
            if (header.Contains("地址", StringComparison.OrdinalIgnoreCase) || 
                header.Contains("Address", StringComparison.OrdinalIgnoreCase))
            {
                columnMap["Address"] = columnIndex;
            }
            // 描述列
            else if (header.Contains("描述", StringComparison.OrdinalIgnoreCase) || 
                     header.Contains("Description", StringComparison.OrdinalIgnoreCase) ||
                     header.Contains("说明", StringComparison.OrdinalIgnoreCase))
            {
                columnMap["Description"] = columnIndex;
            }
            // 级别列
            else if (header.Contains("级别", StringComparison.OrdinalIgnoreCase) || 
                     header.Contains("Level", StringComparison.OrdinalIgnoreCase) ||
                     header.Contains("等级", StringComparison.OrdinalIgnoreCase))
            {
                columnMap["Level"] = columnIndex;
            }
            // 类别列
            else if (header.Contains("类别", StringComparison.OrdinalIgnoreCase) || 
                     header.Contains("Category", StringComparison.OrdinalIgnoreCase) ||
                     header.Contains("分类", StringComparison.OrdinalIgnoreCase))
            {
                columnMap["Category"] = columnIndex;
            }
            // 报警代码列
            else if (header.Contains("代码", StringComparison.OrdinalIgnoreCase) || 
                     header.Contains("Code", StringComparison.OrdinalIgnoreCase) ||
                     header.Contains("编码", StringComparison.OrdinalIgnoreCase))
            {
                columnMap["Code"] = columnIndex;
            }
        }

        return columnMap;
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
    /// 解析数据行
    /// </summary>
    private AlarmDefinition? ParseRow(IXLRow row, Dictionary<string, int> columnMap, string plcName, int rowNum)
    {
        // 读取地址
        var customAddress = row.Cell(columnMap["Address"]).GetString().Trim();
        if (string.IsNullOrWhiteSpace(customAddress))
            return null;

        // 读取描述
        var description = row.Cell(columnMap["Description"]).GetString().Trim();
        if (string.IsNullOrWhiteSpace(description))
            return null;

        // 解析地址
        SiemensAddress? parsedAddress = null;
        try
        {
            parsedAddress = AddressParser.Parse(customAddress);
        }
        catch (Exception ex)
        {
            _logger.Warn($"行 {rowNum} 地址解析失败: {customAddress}, 错误: {ex.Message}");
            // 继续处理，但标记为解析失败
        }

        // 读取级别（可选，默认为2-警告）
        var level = 2;
        if (columnMap.ContainsKey("Level"))
        {
            var levelStr = row.Cell(columnMap["Level"]).GetString().Trim();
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
        if (columnMap.ContainsKey("Category"))
        {
            category = row.Cell(columnMap["Category"]).GetString().Trim();
        }

        // 读取报警代码（可选）
        string? alarmCode = null;
        if (columnMap.ContainsKey("Code"))
        {
            var code = row.Cell(columnMap["Code"]).GetString().Trim();
            if (!string.IsNullOrWhiteSpace(code))
            {
                alarmCode = code;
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
            PlcName = plcName,
            RowNumber = rowNum
        };
    }

    #endregion
}
