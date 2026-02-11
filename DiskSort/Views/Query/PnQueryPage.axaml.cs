using Avalonia.Controls;
using Avalonia.Data.Converters;
using Avalonia.Media;
using ClosedXML.Excel;
using DiskSortMachine.APP.Views.Curves;
using Ursa.Controls;
using ZC.IOC;

namespace DiskSortMachine.APP.Views.Query;

/// <summary>
/// 报警记录查询页面
/// </summary>
public partial class PnQueryPage : UserControl
{
    // 静态转换器：将bool转换为文本
    public static readonly IValueConverter IsHandledToTextConverter = 
        new FuncValueConverter<bool, string>(isHandled => isHandled ? "已处理" : "未处理");

    // 静态转换器：将bool转换为颜色
    public static readonly IValueConverter IsHandledToBrushConverter = 
        new FuncValueConverter<bool, IBrush>(isHandled => 
            isHandled ? new SolidColorBrush(Color.Parse("#28a745")) : new SolidColorBrush(Color.Parse("#dc3545")));
    public PnQueryPage()
    {
        InitializeComponent();
        
        // 配置DataGrid
        MyDataGrid.FrozenColumnCount = 1;
        MyDataGrid.CanUserResizeColumns = true;
        
        this.AttachedToVisualTree += (_, e) =>
        {
            if (DataContext is PnViewModel vm)
            {
                vm.AttachView(this);
            }
        };

        this.Unloaded += (_, e) =>
        {
            // 清理资源
        };
    }

    private Window? _hostWindow;
}

