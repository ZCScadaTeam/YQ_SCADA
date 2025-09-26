using Avalonia.Media;
using CommunityToolkit.Mvvm.ComponentModel;

namespace DiskSortMachine.APP.Views.Curves.CustomCtrl
{
    public partial class DeviceStateViewModel:ViewModelBase
    {
        
        [NotifyPropertyChangedFor(nameof(DeviceStatusBrush))]
        [ObservableProperty] private string deviceStatus = "断开";
        [ObservableProperty] private string currentStep = "工位定位";
        [ObservableProperty] private string runtimeDisplay = "00:42:17";

        public IBrush DeviceStatusBrush =>
            deviceStatus switch
            {
                //"压装开始" => new SolidColorBrush(Colors.Green),
                //"压装结束" => new SolidColorBrush(Colors.Orange),
                "运行中" => new SolidColorBrush(Colors.Green),
                "待机中" => new SolidColorBrush(Colors.Orange),
                "报警" => new SolidColorBrush(Colors.Red),
                "断开" => new SolidColorBrush(Colors.Gray),
                _ => new SolidColorBrush(Colors.Gray)
            };

        public DeviceStateViewModel()
        {
            
        }
    }
}
