using Avalonia.Controls;

namespace DiskSortMachine.APP.Views.Curves.CustomCtrl;

public partial class YieldCtrl : UserControl
{


    /*public static readonly StyledProperty<YieldViewModel> ViewModelProperty =
        AvaloniaProperty.Register<YieldCtrl, YieldViewModel>(nameof(ViewModel));*/


    /*public YieldViewModel ViewModel
    {
        get => GetValue(ViewModelProperty);
        set => SetValue(ViewModelProperty, value);
    }*/
    public YieldCtrl()
    {
        InitializeComponent();
       //  this.ViewModel = new YieldViewModel();
        /*this.GetObservable(ViewModelProperty).Subscribe(vm =>
        {
            this.DataContext = vm;
            Console.WriteLine($"YieldCtrl 收到 ViewModel: {vm?.GetType().Name ?? "null"}");
            
        });*/
    }
}