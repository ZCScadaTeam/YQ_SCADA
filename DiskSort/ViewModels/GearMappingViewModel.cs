using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DiskSortMachine.APP.Models;
using DiskSortMachine.APP.Models.Enums;
using DiskSortMachine.APP.Services.Business;
using DiskSortMachine.APP.Views;
using INET.Tools;
using ZC.IOC;

namespace DiskSortMachine.APP.ViewModels;

/// <summary>
/// 档位配置视图模型
/// </summary>
public partial class GearMappingViewModel : ViewModelBase
{
    private readonly GearMappingService _mappingService;
    private readonly AppLogger _logger;
    
    /// <summary>
    /// 工位列表
    /// </summary>
    public ObservableCollection<string> Workstations { get; }
    
    /// <summary>
    /// 方向列表
    /// </summary>
    public ObservableCollection<string> Directions { get; }
    
    /// <summary>
    /// 当前选中工位
    /// </summary>
    [ObservableProperty]
    private string _selectedWorkstation = "工位一";
    
    /// <summary>
    /// 档位选择列表（1-105）
    /// </summary>
    public ObservableCollection<GearSelectionItem> GearSelections { get; }
    
    /// <summary>
    /// 分组选择列表（21组）
    /// </summary>
    public ObservableCollection<GearGroupItem> GroupSelections { get; }
    
    /// <summary>
    /// 配置列表
    /// </summary>
    public ObservableCollection<GearMappingItem> MappingList { get; }
    
    /// <summary>
    /// 方向输入
    /// </summary>
    [ObservableProperty]
    private string _directionInput = "直流";
    
    /// <summary>
    /// 选中的配置项
    /// </summary>
    [ObservableProperty]
    private GearMappingItem? _selectedMappingItem;
    
    public GearMappingViewModel(
        [Inject(Name = "@GearMapping")] AppLogger logger,
        GearMappingService mappingService)
    {
        _logger = logger;
        _mappingService = mappingService;
        
        // 初始化工位列表
        Workstations = new ObservableCollection<string>
        {
            "工位一",
            "工位二",
            "工位三"
        };
        
        // 初始化方向列表
        Directions = new ObservableCollection<string>
        {
            "直流",
            "侧流"
        };
        
        // 初始化档位选择列表（1-105）
        GearSelections = new ObservableCollection<GearSelectionItem>();
        for (byte i = 1; i <= 105; i++)
        {
            var item = new GearSelectionItem { GearNumber = i };
            item.PropertyChanged += (s, e) =>
            {
                if (e.PropertyName == nameof(GearSelectionItem.IsSelected))
                {
                    UpdateGroupCheckState();
                }
            };
            GearSelections.Add(item);
        }
        
        // 初始化分组选择列表（21组）
        GroupSelections = new ObservableCollection<GearGroupItem>();
        for (int i = 0; i < 21; i++)
        {
            var group = new GearGroupItem { GroupIndex = i };
            group.PropertyChanged += (s, e) =>
            {
                if (e.PropertyName == nameof(GearGroupItem.IsChecked) && s is GearGroupItem g)
                {
                    OnGroupSelectionChanged(g);
                }
            };
            GroupSelections.Add(group);
        }
        
        // 初始化配置列表
        MappingList = new ObservableCollection<GearMappingItem>();
        
        // 加载初始数据
        RefreshMappingList();
    }
    
    /// <summary>
    /// 工位选择改变时
    /// </summary>
    partial void OnSelectedWorkstationChanged(string value)
    {
        RefreshMappingList();
    }
    
    /// <summary>
    /// 选中的配置项改变时
    /// </summary>
    partial void OnSelectedMappingItemChanged(GearMappingItem? value)
    {
        if (value != null)
        {
            DirectionInput = value.DirectionText;
        }
    }
    
    /// <summary>
    /// 分组选择改变时
    /// </summary>
    private void OnGroupSelectionChanged(GearGroupItem group)
    {
        int startIndex = group.StartGear - 1;
        int endIndex = group.EndGear - 1;
        
        for (int i = startIndex; i <= endIndex && i < GearSelections.Count; i++)
        {
            GearSelections[i].IsSelected = group.IsChecked;
        }
    }
    
    /// <summary>
    /// 更新分组复选框状态
    /// </summary>
    private void UpdateGroupCheckState()
    {
        foreach (var group in GroupSelections)
        {
            int startIndex = group.StartGear - 1;
            int endIndex = group.EndGear - 1;
            
            bool allChecked = true;
            for (int i = startIndex; i <= endIndex && i < GearSelections.Count; i++)
            {
                if (!GearSelections[i].IsSelected)
                {
                    allChecked = false;
                    break;
                }
            }
            
            group.IsChecked = allChecked;
        }
    }
    
    /// <summary>
    /// 设置档位映射
    /// </summary>
    [RelayCommand]
    private void SetMapping()
    {
        try
        {
            // 验证输入
            if (string.IsNullOrWhiteSpace(DirectionInput))
            {
                _logger.Warn("请输入方向");
                return;
            }
            
            // 获取选中的档位
            var selectedGears = GearSelections.Where(g => g.IsSelected).ToList();
            if (selectedGears.Count == 0)
            {
                _logger.Warn("请至少选择一个档位");
                return;
            }
            
            // 解析方向
            FlowDirection direction = DirectionInput.Trim() switch
            {
                "直流" => FlowDirection.Straight,
                "侧流" => FlowDirection.Side,
                _ => FlowDirection.Unknown
            };
            
            if (direction == FlowDirection.Unknown)
            {
                _logger.Warn("方向只能是'直流'或'侧流'");
                return;
            }
            
            // 批量设置
            foreach (var gear in selectedGears)
            {
                _mappingService.AddOrUpdateMapping(SelectedWorkstation, gear.GearNumber, direction);
            }
            
            _logger.Info($"成功为 {selectedGears.Count} 个档位设置方向: {DirectionInput}");
            
            // 刷新列表
            RefreshMappingList();
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "设置档位映射失败");
        }
    }
    
    /// <summary>
    /// 删除档位映射
    /// </summary>
    [RelayCommand]
    private void DeleteMapping()
    {
        try
        {
            // 获取选中的档位
            var selectedGears = GearSelections.Where(g => g.IsSelected).ToList();
            if (selectedGears.Count == 0)
            {
                _logger.Warn("请至少选择一个档位");
                return;
            }
            
            // 批量删除
            foreach (var gear in selectedGears)
            {
                _mappingService.RemoveMapping(SelectedWorkstation, gear.GearNumber);
            }
            
            _logger.Info($"成功删除 {selectedGears.Count} 个档位的映射");
            
            // 刷新列表
            RefreshMappingList();
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "删除档位映射失败");
        }
    }
    
    /// <summary>
    /// 反选档位
    /// </summary>
    [RelayCommand]
    private void InvertSelection()
    {
        foreach (var gear in GearSelections)
        {
            gear.IsSelected = !gear.IsSelected;
        }
        
        UpdateGroupCheckState();
    }
    
    /// <summary>
    /// 全选档位
    /// </summary>
    [RelayCommand]
    private void SelectAll()
    {
        foreach (var gear in GearSelections)
        {
            gear.IsSelected = true;
        }
        
        UpdateGroupCheckState();
    }
    
    /// <summary>
    /// 取消全选
    /// </summary>
    [RelayCommand]
    private void ClearSelection()
    {
        foreach (var gear in GearSelections)
        {
            gear.IsSelected = false;
        }
        
        UpdateGroupCheckState();
    }
    
    /// <summary>
    /// 刷新配置列表
    /// </summary>
    [RelayCommand]
    private void RefreshMappingList()
    {
        try
        {
            MappingList.Clear();
            
            var mappings = _mappingService.GetAllMappings(SelectedWorkstation);
            
            foreach (var mapping in mappings.OrderBy(m => m.Key))
            {
                MappingList.Add(new GearMappingItem
                {
                    GearNumber = mapping.Key,
                    Direction = mapping.Value,
                    Workstation = SelectedWorkstation
                });
            }
            
            // 更新选择状态
            UpdateSelectionFromMappings(mappings);
            
            _logger.Debug($"已加载 {SelectedWorkstation} 的 {MappingList.Count} 个档位配置");
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "刷新配置列表失败");
        }
    }
    
    /// <summary>
    /// 根据配置更新选择状态
    /// </summary>
    private void UpdateSelectionFromMappings(Dictionary<byte, FlowDirection> mappings)
    {
        foreach (var gear in GearSelections)
        {
            gear.IsSelected = mappings.ContainsKey(gear.GearNumber);
        }
        
        UpdateGroupCheckState();
    }
}
