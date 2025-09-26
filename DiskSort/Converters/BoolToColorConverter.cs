using System;
using System.Globalization;
using Avalonia.Data.Converters;
using Avalonia.Media;

namespace DiskSortMachine.APP.Converters;

public class BoolToColorConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is bool boolValue && parameter is string colorString)
        {
            var colors = colorString.Split(':');
            if (colors.Length == 2)
            {
                var trueColor = colors[0];
                var falseColor = colors[1];
                
                var colorHex = boolValue ? trueColor : falseColor;
                
                if (Color.TryParse(colorHex, out var color))
                {
                    return new SolidColorBrush(color);
                }
            }
        }
        
        // 默认返回透明色
        return new SolidColorBrush(Colors.Transparent);
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }
} 