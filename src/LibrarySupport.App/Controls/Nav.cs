using System.Windows;

namespace LibrarySupport.App.Controls;

/// <summary>사이드바 버튼에 붙이는 아이콘 글리프 (Segoe Fluent Icons 코드).</summary>
public static class Nav
{
    public static readonly DependencyProperty IconProperty = DependencyProperty.RegisterAttached(
        "Icon", typeof(string), typeof(Nav), new PropertyMetadata(string.Empty));

    public static string GetIcon(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (string)element.GetValue(IconProperty);
    }

    public static void SetIcon(DependencyObject element, string value)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(IconProperty, value);
    }
}
