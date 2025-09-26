using System.Globalization;
using Avalonia.Data.Converters;
using Avalonia.Media;

namespace DiskSortMachine.APP.Converter;

public class SelectedBackgroundConverter:IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
       var isSelected = value as bool? ?? false;
       return isSelected
           ? new SolidColorBrush(Color.FromRgb(220,248,220))
           : new SolidColorBrush(Colors.Transparent);
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}