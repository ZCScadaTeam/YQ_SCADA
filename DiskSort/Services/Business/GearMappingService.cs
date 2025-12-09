using DiskSortMachine.APP.Models.Enums;
using INET.Tools;
using System.Text.Json;
using ZC.IOC;

namespace DiskSortMachine.APP.Services.Business;

/// <summary>
/// 档位映射服务
/// </summary>
public class GearMappingService
{
    private readonly AppLogger _logger;
    private readonly Dictionary<string, Dictionary<byte, FlowDirection>> _mappings = new();
    private readonly string _configPath = "Assets/Configs/GearMapping.json";
    
    public GearMappingService([Inject(Name = "@GearMapping")] AppLogger logger)
    {
        _logger = logger;
        LoadMappings();
    }
    
    /// <summary>
    /// 加载映射配置
    /// </summary>
    private void LoadMappings()
    {
        try
        {
            if (!File.Exists(_configPath))
            {
                _logger.Warn($"档位映射配置文件不存在: {_configPath}，使用默认配置");
                InitializeDefaultMappings();
                SaveMappings();
                return;
            }
            
            var json = File.ReadAllText(_configPath);
            var config = JsonSerializer.Deserialize<Dictionary<string, Dictionary<string, string>>>(json);
            
            if (config == null)
            {
                _logger.Error("档位映射配置解析失败");
                InitializeDefaultMappings();
                return;
            }
            
            foreach (var station in config)
            {
                var stationMappings = new Dictionary<byte, FlowDirection>();
                
                foreach (var gear in station.Value)
                {
                    if (byte.TryParse(gear.Key, out var gearNumber))
                    {
                        var direction = gear.Value.ToLower() switch
                        {
                            "直流" or "direct" or "straight" => FlowDirection.Straight,
                            "侧流" or "side" => FlowDirection.Side,
                            _ => FlowDirection.Straight
                        };
                        
                        stationMappings[gearNumber] = direction;
                    }
                }
                
                _mappings[station.Key] = stationMappings;
            }
            
            _logger.Info($"档位映射配置加载成功，共{_mappings.Count}个工位");
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "加载档位映射配置失败");
            InitializeDefaultMappings();
        }
    }
    
    /// <summary>
    /// 初始化默认映射
    /// </summary>
    private void InitializeDefaultMappings()
    {
        // 默认所有档位都是直流
        _mappings.Clear();
        _mappings["工位一"] = new Dictionary<byte, FlowDirection>();
        _mappings["工位二"] = new Dictionary<byte, FlowDirection>();
        _mappings["工位三"] = new Dictionary<byte, FlowDirection>();
        
        _logger.Info("使用默认档位映射配置");
    }
    
    /// <summary>
    /// 保存映射配置
    /// </summary>
    public void SaveMappings()
    {
        try
        {
            var config = new Dictionary<string, Dictionary<string, string>>();
            
            foreach (var station in _mappings)
            {
                var stationConfig = new Dictionary<string, string>();
                
                foreach (var gear in station.Value)
                {
                    var directionText = gear.Value switch
                    {
                        FlowDirection.Straight => "直流",
                        FlowDirection.Side => "侧流",
                        _ => "直流"
                    };
                    stationConfig[gear.Key.ToString()] = directionText;
                }
                
                config[station.Key] = stationConfig;
            }
            
            var json = JsonSerializer.Serialize(config, new JsonSerializerOptions 
            { 
                WriteIndented = true,
                Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping
            });
            
            var directory = Path.GetDirectoryName(_configPath);
            if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
            {
                Directory.CreateDirectory(directory);
            }
            
            File.WriteAllText(_configPath, json);
            
            _logger.Info("档位映射配置保存成功");
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "保存档位映射配置失败");
        }
    }
    
    /// <summary>
    /// 获取分流方向
    /// </summary>
    public FlowDirection GetDirection(string stationName, byte gearNumber)
    {
        if (!_mappings.ContainsKey(stationName))
        {
            _logger.Warn($"未找到工位 {stationName} 的映射配置，默认直流");
            return FlowDirection.Straight;
        }
        
        var stationMappings = _mappings[stationName];
        
        if (stationMappings.ContainsKey(gearNumber))
        {
            var direction = stationMappings[gearNumber];
            _logger.Debug($"{stationName} Bin{gearNumber} -> {direction}");
            return direction;
        }
        
        _logger.Warn($"{stationName} Bin{gearNumber} 未配置，默认直流");
        return FlowDirection.Straight;
    }
    
    /// <summary>
    /// 设置分流方向
    /// </summary>
    public void SetDirection(string stationName, byte gearNumber, FlowDirection direction)
    {
        if (!_mappings.ContainsKey(stationName))
        {
            _mappings[stationName] = new Dictionary<byte, FlowDirection>();
        }
        
        _mappings[stationName][gearNumber] = direction;
        _logger.Info($"设置 {stationName} Bin{gearNumber} -> {direction}");
        
        // 自动保存配置
        SaveMappings();
    }
    
    /// <summary>
    /// 添加或更新映射（兼容方法）
    /// </summary>
    public void AddOrUpdateMapping(string stationName, byte gearNumber, FlowDirection direction)
    {
        SetDirection(stationName, gearNumber, direction);
    }
    
    /// <summary>
    /// 删除映射
    /// </summary>
    public void RemoveMapping(string stationName, byte gearNumber)
    {
        if (_mappings.ContainsKey(stationName) && _mappings[stationName].ContainsKey(gearNumber))
        {
            _mappings[stationName].Remove(gearNumber);
            _logger.Info($"删除 {stationName} Bin{gearNumber} 的映射");
            
            // 自动保存配置
            SaveMappings();
        }
    }
    
    /// <summary>
    /// 获取所有映射（兼容方法）
    /// </summary>
    public Dictionary<byte, FlowDirection> GetAllMappings(string stationName)
    {
        return GetStationMappings(stationName);
    }
    
    /// <summary>
    /// 获取工位的所有映射
    /// </summary>
    public Dictionary<byte, FlowDirection> GetStationMappings(string stationName)
    {
        if (_mappings.ContainsKey(stationName))
        {
            return new Dictionary<byte, FlowDirection>(_mappings[stationName]);
        }
        
        return new Dictionary<byte, FlowDirection>();
    }
}
