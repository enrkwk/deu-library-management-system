using System.Globalization;
using System.Windows;
using System.Windows.Data;

namespace LibrarySupport.App.Converters;

/// <summary>숫자 → 비율 너비(GridLength *). 비율 막대의 각 구간 너비에 씁니다.</summary>
public sealed class StarLengthConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        var n = value switch
        {
            int i => i,
            double d => d,
            _ => 0d,
        };
        return new GridLength(Math.Max(0, n), GridUnitType.Star);
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}
