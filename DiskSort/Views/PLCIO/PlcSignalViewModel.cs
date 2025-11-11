using System.Collections.ObjectModel;
using System.Globalization;
using System.Reflection;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using DiskSortMachine.APP.Attribute;

namespace DiskSortMachine.APP.Views.PLCIO;

public partial class PlcSignalViewModel:ViewModelBase
{
    public PlcSignalViewModel()
    {
        _signalUpdater = new SignalCollectionUpdater<PlcSignalInfo>(
            Signals, (a, b) => a.Id == b.Id,
            (target, newItem) => target.UpdateFrom(newItem));
    }

    /*public PlcSignalViewModel(PlcService plcService)
    {
      //  plcService.Data;
    }*/
    private readonly SignalCollectionUpdater<PlcSignalInfo> _signalUpdater;
    public ObservableCollection<PlcSignalInfo> Signals { get; } = new();
    
    private bool _viewVisible = false;

    public void MarkViewReady(bool flag) => _viewVisible = flag;
    
    public async Task LoadFromAsync<T>(T source)
    {
        if (_viewVisible==false)
        {
            //界面没有准备好
            return;
        }

        // 💡 后台线程生成新的列表
        if (source != null)
        {
            var newSignals = ExtractDisplaySignals(source);
            // ✅ UI线程安全更新
            await Dispatcher.UIThread.InvokeAsync(() =>
            {
                _signalUpdater.Update(newSignals);
                /*Signals.Clear();
                foreach (var item in newSignals)
                {
                    Signals.Add(item);
                }*/
            });
        }
    }
    
    public static List<PlcSignalInfo> ExtractDisplaySignals(object source)
    {
        var result = new List<PlcSignalInfo>();
        var props = source.GetType().GetProperties();
        int Id = 0;
        foreach (var prop in props)
        {
            var attr = prop.GetCustomAttribute<DataDisplayAttribute>();
            if (attr == null) continue;

            var rawValue = prop.GetValue(source);
            var formattedValue = FormatValue(rawValue, attr.Format);
            Id++;
            result.Add(new PlcSignalInfo
            {
                Id = Id,
                Name = attr.Name,
                Description = attr.Description,
                Addr = attr.Address,
                ValueType = prop.PropertyType,
                Value = formattedValue 
            });
        }
        return result;
    }

    public static string FormatValue(object? value, string? format)
    {
        if (value == null) return "";

        return format switch
        {
            null => value.ToString() ?? "",
            _ when value is IFormattable f => f.ToString(format, CultureInfo.InvariantCulture),
            _ => value.ToString() ?? ""
        };
    }

    
   
    public partial class PlcSignalInfo:ObservableObject
    {
        [ObservableProperty]
        private int id;

        [ObservableProperty]
        private string name = "";

        [ObservableProperty]
        private string description = "";

        [ObservableProperty]
        private string addr;

        [ObservableProperty]
        private Type valueType = typeof(object);

        [ObservableProperty]
        private string value = "";


        public void UpdateFrom(PlcSignalInfo target)
        {
            Name = target.Name;
            Description = target.Description;
            Addr = target.Addr;
            ValueType = target.ValueType;
            Value = target.Value;
        }
    }
}