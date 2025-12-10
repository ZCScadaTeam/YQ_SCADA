using System.Collections.ObjectModel;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DiskSortMachine.APP.Models;
using DiskSortMachine.APP.Models.Enums;
using DiskSortMachine.APP.Services.Business;
using DiskSortMachine.APP.Views;
using INET.Tools;
using Ursa.Controls;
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
    /// 方向列表（只有侧流）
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
    /// 配置列表
    /// </summary>
    public ObservableCollection<GearMappingItem> MappingList { get; }
    
    /// <summary>
    /// 方向输入（固定为侧流）
    /// </summary>
    [ObservableProperty]
    private string _directionInput = "侧流";
    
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
        
        // 初始化方向列表（只有侧流）
        Directions = new ObservableCollection<string>
        {
            "侧流"
        };
        
        // 初始化档位选择列表（1-105）
        GearSelections = new ObservableCollection<GearSelectionItem>();
        for (byte i = 1; i <= 105; i++)
        {
            GearSelections.Add(new GearSelectionItem { GearNumber = i });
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
    /// 设置档位映射（勾选的为侧流，未勾选的为直流）
    /// </summary>
    [RelayCommand]
    private async Task SetMapping()
    {
        try
        {
            // 获取选中的档位（侧流）
            var selectedGears = GearSelections.Where(g => g.IsSelected).Select(g => g.GearNumber).ToList();
            
            // 获取未选中的档位（直流）
            var unselectedGears = GearSelections.Where(g => !g.IsSelected).Select(g => g.GearNumber).ToList();
            
            int totalCount = 0;
            
            // 设置选中的为侧流
            if (selectedGears.Count > 0)
            {
                foreach (var gearNumber in selectedGears)
                {
                    _mappingService.AddOrUpdateMapping(SelectedWorkstation, gearNumber, FlowDirection.Side);
                    totalCount++;
                }
                _logger.Info($"成功为 {selectedGears.Count} 个档位设置为侧流");
            }
            
            // 设置未选中的为直流
            if (unselectedGears.Count > 0)
            {
                foreach (var gearNumber in unselectedGears)
                {
                    _mappingService.AddOrUpdateMapping(SelectedWorkstation, gearNumber, FlowDirection.Straight);
                    totalCount++;
                }
                _logger.Info($"成功为 {unselectedGears.Count} 个档位设置为直流");
            }
            
            _logger.Info($"档位配置完成，共设置 {totalCount} 个档位");
            
            // 刷新列表
            RefreshMappingList();
            
            // 显示成功提示弹窗
            await MessageBox.ShowAsync(
                $"档位配置已保存！\n\n" +
                $"工位：{SelectedWorkstation}\n" +
                $"侧流档位：{selectedGears.Count} 个\n" +
                $"直流档位：{unselectedGears.Count} 个\n" +
                $"总计：{totalCount} 个档位",
                "保存成功",
                button: MessageBoxButton.OK,
                icon: MessageBoxIcon.Success);
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "设置档位映射失败");
            
            // 显示错误提示弹窗
            await MessageBox.ShowAsync(
                $"档位配置保存失败！\n\n错误信息：{ex.Message}",
                "保存失败",
                button: MessageBoxButton.OK,
                icon: MessageBoxIcon.Error);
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
        for (int i = 0; i < GearSelections.Count; i++)
        {
            GearSelections[i].IsSelected = !GearSelections[i].IsSelected;
        }
        
        _logger.Debug("已反选所有档位");
    }
    
    /// <summary>
    /// 全选档位
    /// </summary>
    [RelayCommand]
    private void SelectAll()
    {
        for (int i = 0; i < GearSelections.Count; i++)
        {
            GearSelections[i].IsSelected = true;
        }
        
        _logger.Debug("已全选所有档位");
    }
    
    /// <summary>
    /// 取消全选
    /// </summary>
    [RelayCommand]
    private void ClearSelection()
    {
        for (int i = 0; i < GearSelections.Count; i++)
        {
            GearSelections[i].IsSelected = false;
        }
        
        _logger.Debug("已清空所有选择");
    }
    
    /// <summary>
    /// 刷新配置列表（只显示侧流档位）
    /// </summary>
    [RelayCommand]
    private void RefreshMappingList()
    {
        try
        {
            MappingList.Clear();
            
            var mappings = _mappingService.GetAllMappings(SelectedWorkstation);
            
            // 只添加侧流的档位到列表
            foreach (var mapping in mappings.OrderBy(m => m.Key))
            {
                if (mapping.Value == FlowDirection.Side)
                {
                    MappingList.Add(new GearMappingItem
                    {
                        GearNumber = mapping.Key,
                        Direction = mapping.Value,
                        Workstation = SelectedWorkstation
                    });
                }
            }
            
            // 更新选择状态
            UpdateSelectionFromMappings(mappings);
            
            _logger.Debug($"已加载 {SelectedWorkstation} 的 {MappingList.Count} 个侧流档位配置");
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "刷新配置列表失败");
        }
    }
    
    /// <summary>
    /// 根据配置更新选择状态（只勾选侧流的档位）
    /// </summary>
    private void UpdateSelectionFromMappings(Dictionary<byte, FlowDirection> mappings)
    {
        for (int i = 0; i < GearSelections.Count; i++)
        {
            var gearNumber = GearSelections[i].GearNumber;
            
            // 只有配置为侧流的才勾选
            if (mappings.TryGetValue(gearNumber, out var direction))
            {
                GearSelections[i].IsSelected = (direction == FlowDirection.Side);
            }
            else
            {
                // 未配置的默认不勾选（直流）
                GearSelections[i].IsSelected = false;
            }
        }
    }
}
