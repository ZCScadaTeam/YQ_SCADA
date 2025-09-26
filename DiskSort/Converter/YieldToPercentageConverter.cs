using System.Globalization;
using Avalonia.Data.Converters;

namespace DiskSortMachine.APP.Converter;

public class YieldToPercentageConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is float yield)
        {
            return $"{yield * 100:F2}%"; // 保留两位小数并加上 %
        }
        return "N/A";
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        throw new NotImplementedException(); // 通常不需要反向转换
    }
}
