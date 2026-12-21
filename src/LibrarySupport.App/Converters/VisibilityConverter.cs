using System.Collections;
using System.Globalization;
using System.Windows;
using System.Windows.Data;

namespace LibrarySupport.App.Converters;

/// <summary>
/// 값이 "있으면"(true, null 아님, 빈 문자열/빈 컬렉션 아님, 0 아님) Visible.
/// ConverterParameter=Invert 로 반대.
/// </summary>
public sealed class VisibilityConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        var present = value switch
        {
            null => false,
            bool b => b,
            string s => s.Length > 0,
            int i => i != 0,
            ICollection c => c.Count > 0,
            _ => true,
        };
        if (parameter is "Invert")
        {
            present = !present;
        }

        return present ? Visibility.Visible : Visibility.Collapsed;
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}
