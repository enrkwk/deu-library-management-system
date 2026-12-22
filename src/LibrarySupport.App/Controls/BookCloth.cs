using System.Globalization;
using System.Windows;
using System.Windows.Documents;
using System.Windows.Media;

namespace LibrarySupport.App.Controls;

/// <summary>표지 바탕색, 무늬색, 글자색 한 벌.</summary>
internal sealed record ClothTone(Brush Base, Brush Motif, Brush Ink);

/// <summary>
/// 표지 이미지가 없는 책에 입히는 색과 무늬를 정합니다.
/// ISBN으로 고르므로 같은 책은 목록, 상세, 서가 어디서나 같은 모습입니다.
/// </summary>
internal static class BookCloth
{
    public const int MotifCount = 5;

    private static readonly ClothTone[] Tones =
    [
        Tone("#B4493B", "#C7665A", "#FFFFFF"),
        Tone("#A9CBE8", "#8AB6DB", "#12304F"),
        Tone("#2C6A55", "#41846D", "#FFFFFF"),
        Tone("#E0AC45", "#ECC474", "#3A2A05"),
        Tone("#2A62A5", "#437ABB", "#FFFFFF"),
        Tone("#E6E8EC", "#CDD3DB", "#1F2937"),
        Tone("#6C4260", "#875B7A", "#FFFFFF"),
        Tone("#237A7F", "#3E9599", "#FFFFFF"),
        Tone("#E58A6B", "#EFA88F", "#3B160A"),
        Tone("#5A6B82", "#74859B", "#FFFFFF"),
    ];

    /// <summary>실행할 때마다 바뀌는 string.GetHashCode 대신 쓰는 고정 해시 (FNV-1a 방식, 시작값은 색이 고르게 섞이도록 고름).</summary>
    public static uint Hash(string? key)
    {
        var hash = 2166136629u;
        foreach (var c in key ?? string.Empty)
        {
            hash = unchecked((hash ^ c) * 16777619u);
        }

        // 끝자리만 다른 ISBN도 고르게 흩어지도록 한 번 더 섞습니다.
        hash ^= hash >> 15;
        hash = unchecked(hash * 2246822519u);
        return hash ^ (hash >> 13);
    }

    public static ClothTone ToneFor(string? isbn) => Tones[Hash(isbn) % (uint)Tones.Length];

    public static FormattedText Text(FrameworkElement owner, string text, double size, FontWeight weight, Brush brush)
        => new(
            text,
            CultureInfo.CurrentUICulture,
            FlowDirection.LeftToRight,
            new Typeface(TextElement.GetFontFamily(owner), FontStyles.Normal, weight, FontStretches.Normal),
            size,
            brush,
            VisualTreeHelper.GetDpi(owner).PixelsPerDip);

    private static ClothTone Tone(string baseColor, string motif, string ink) => new(Brush(baseColor), Brush(motif), Brush(ink));

    internal static SolidColorBrush Brush(string hex)
    {
        var brush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));
        brush.Freeze();
        return brush;
    }
}
