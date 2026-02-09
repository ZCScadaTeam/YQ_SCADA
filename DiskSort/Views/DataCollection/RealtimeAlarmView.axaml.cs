using Avalonia;
using Avalonia.Controls;
using Avalonia.Data.Converters;
using Avalonia.Markup.Xaml;
using Avalonia.Media;
using System.Globalization;

namespace DiskSortMachine.APP.Views.DataCollection;

public partial class RealtimeAlarmView : UserControl
{
    public RealtimeAlarmView()
    {
        InitializeComponent();
    }

    // 报警级别转颜色转换器
    public static readonly IValueConverter AlarmLevelToColorConverter =
        new FuncValueConverter<int, IBrush>(level =>
        {
            var color = level switch
            {
                1 => "#17a2b8", // 低级 - 青色
                2 => "#ffc107", // 中级 - 黄色
                3 => "#fd7e14", // 高级 - 橙色
                4 => "#dc3545", // 严重 - 红色
                _ => "#6c757d" // 未知 - 灰色
            };
            return Brush.Parse(color);
        });

    // 报警级别转文本转换器
    public static readonly IValueConverter AlarmLevelToTextConverter =
        new FuncValueConverter<int, string>(level =>
        {
            return level switch
            {
                1 => "低级",
                2 => "中级",
                3 => "高级",
                4 => "严重",
                _ => "未知"
            };
        });

    // 报警状态转颜色转换器
    public static readonly IValueConverter AlarmStatusToColorConverter =
        new FuncValueConverter<bool, IBrush>(isActive =>
        {
            var color = isActive ? "#dc3545" : "#28a745"; // 激活-红色，解除-绿色
            return Brush.Parse(color);
        });

    // 报警状态转文本转换器
    public static readonly IValueConverter AlarmStatusToTextConverter =
        new FuncValueConverter<bool, string>(isActive => { return isActive ? "激活" : "解除"; });

    // 布尔值转状态文本转换器
    public static readonly IValueConverter BoolToStatusConverter =
        new FuncValueConverter<bool, string>(value => { return value ? "已启用" : "已禁用"; });

    // 布尔值转颜色转换器
    public static readonly IValueConverter BoolToColorConverter =
        new FuncValueConverter<bool, IBrush>(value =>
        {
            var color = value ? "#28a745" : "#6c757d"; // 启用-绿色，禁用-灰色
            return Brush.Parse(color);
        });

    // 布尔值转自动刷新按钮文本转换器
    public static readonly IValueConverter BoolToAutoRefreshTextConverter =
        new FuncValueConverter<bool, string>(value => { return value ? "⏸️ 停止刷新" : "▶️ 启动刷新"; });


    // 序号转换器（简化版，直接返回索引）
    public static readonly IValueConverter IndexConverter =
        new FuncValueConverter<object, string>((item) =>
        {
            return ""; // 序号将通过其他方式显示
        });
}
