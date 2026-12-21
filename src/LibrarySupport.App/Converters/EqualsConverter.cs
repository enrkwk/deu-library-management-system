using System.Globalization;
using System.Windows.Data;

namespace LibrarySupport.App.Converters;

/// <summary>두 값이 같으면 true. 사이드바에서 현재 화면 버튼을 표시할 때 씁니다.</summary>
public sealed class EqualsConverter : IMultiValueConverter
{
    public object Convert(object[] values, Type targetType, object? parameter, CultureInfo culture)
        => values is [var a, var b] && a is not null && Equals(a, b);

    public object[] ConvertBack(object? value, Type[] targetTypes, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}
