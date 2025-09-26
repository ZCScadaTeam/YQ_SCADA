using System.Collections.ObjectModel;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using DiskSortMachine.APP.Models;

namespace DiskSortMachine.APP.UIInterface;

public partial class AutoTestUiProxy:ObservableObject
{
    private readonly Dispatcher _dispatcher;
    
    [ObservableProperty]
    private ObservableCollection<SubDiskData> _subDataList;

    public AutoTestUiProxy(Dispatcher dispatcher, ObservableCollection<SubDiskData> subDataList)
    {
        _dispatcher = dispatcher;
        _subDataList = subDataList;
    }

    public void AddSubData(SubDiskData item)
    {
        _dispatcher.Post(() => SubDataList.Add(item));
    }

    // 可扩展更多 UI 更新方法
}
