using System;
using System.Globalization;
using Avalonia.Data.Converters;
using Avalonia.Media;

namespace DiskSortMachine.APP.Views.AA_Main;

/// <summary>
/// 连接状态转颜色转换器
/// </summary>
public class StatusToBrushConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is string status)
        {
            return status switch
            {
                "已连接" => new SolidColorBrush(Color.Parse("#4CAF50")), // 绿色
                "未连接" => new SolidColorBrush(Color.Parse("#F44336")), // 红色
                "连接中" => new SolidColorBrush(Color.Parse("#FF9800")), // 橙色
                _ => new SolidColorBrush(Color.Parse("#9E9E9E"))         // 灰色
            };
        }
        
        return new SolidColorBrush(Color.Parse("#9E9E9E"));
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}
