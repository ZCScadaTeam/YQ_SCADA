using CommunityToolkit.Mvvm.ComponentModel;

namespace DiskSortMachine.APP.Models;

public partial class PrintParameter : ObservableObject
{
    [ObservableProperty] private string description;

    [ObservableProperty] private string key;

    [ObservableProperty] private string value;

    [ObservableProperty] private bool _isCharacterTemplate;
}