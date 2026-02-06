using System;
using System.Globalization;
using Avalonia.Data.Converters;
using Avalonia.Media;

namespace DiskSortMachine.APP.Converter;

/// <summary>
/// 将选中状态转换为指示器背景色
/// </summary>
public class SelectedIndicatorConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        var isSelected = value as bool? ?? false;
        return isSelected
            ? new SolidColorBrush(Color.FromRgb(0, 120, 212)) // #0078D4
            : new SolidColorBrush(Colors.Transparent);
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}
