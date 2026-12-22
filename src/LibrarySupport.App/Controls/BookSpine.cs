using System.Windows;
using System.Windows.Media;

namespace LibrarySupport.App.Controls;

/// <summary>
/// 서가에 꽂힌 책등. 한글 제목은 실제 책등처럼 한 글자씩 세로로, 영문·숫자는 옆으로 눕혀 씁니다.
/// 대여 중인 책은 점선 빈자리로 그립니다.
/// </summary>
public sealed class BookSpine : FrameworkElement
{
    private const double FontSize = 13.5;
    private const double CharStep = 16;
    private const double SpaceStep = 6;
    private const double Inset = 18;
    private const double MaxSpineHeight = 192;

    public static readonly DependencyProperty IsbnProperty = Register<string>(nameof(Isbn), string.Empty);
    public static readonly DependencyProperty TitleProperty = Register<string>(nameof(Title), string.Empty);
    public static readonly DependencyProperty IsOutProperty = Register(nameof(IsOut), false);
    public static readonly DependencyProperty IsOverdueProperty = Register(nameof(IsOverdue), false);

    private static readonly SolidColorBrush Shade = BookCloth.Brush("#26000000");
    private static readonly SolidColorBrush Light = BookCloth.Brush("#2EFFFFFF");
    private static readonly SolidColorBrush SlotFill = BookCloth.Brush("#0DFFFFFF");
    private static readonly SolidColorBrush SlotLine = BookCloth.Brush("#66FFFFFF");
    private static readonly SolidColorBrush SlotText = BookCloth.Brush("#A8BBD1");
    private static readonly SolidColorBrush OverdueLine = BookCloth.Brush("#F2A097");

    public string Isbn { get => (string)GetValue(IsbnProperty); set => SetValue(IsbnProperty, value); }
    public string Title { get => (string)GetValue(TitleProperty); set => SetValue(TitleProperty, value); }
    public bool IsOut { get => (bool)GetValue(IsOutProperty); set => SetValue(IsOutProperty, value); }
    public bool IsOverdue { get => (bool)GetValue(IsOverdueProperty); set => SetValue(IsOverdueProperty, value); }

    /// <summary>두께와 높이는 책마다 조금씩 다르되, 제목이 들어갈 만큼은 확보합니다.</summary>
    protected override Size MeasureOverride(Size availableSize)
    {
        var hash = BookCloth.Hash(Isbn);
        var height = Math.Max(140 + (hash / 64 % 5 * 10), TitleLength() + (Inset * 2));
        return new Size(38 + (hash / 512 % 5 * 4), Math.Min(MaxSpineHeight, height));
    }

    protected override void OnRender(DrawingContext drawingContext)
    {
        ArgumentNullException.ThrowIfNull(drawingContext);
        double w = ActualWidth, h = ActualHeight;
        if (w <= 0 || h <= 0)
        {
            return;
        }

        if (IsOut)
        {
            var line = IsOverdue ? OverdueLine : SlotLine;
            var pen = new Pen(line, 1) { DashStyle = new DashStyle([4, 3], 0) };
            drawingContext.DrawRoundedRectangle(SlotFill, pen, new Rect(0.5, 0.5, w - 1, h - 0.5), 3, 3);
            DrawTitle(drawingContext, IsOverdue ? OverdueLine : SlotText, w, h);
            return;
        }

        var tone = BookCloth.ToneFor(Isbn);
        var body = new Rect(0, 0, w, h);
        drawingContext.PushClip(new RectangleGeometry(new Rect(0, 0, w, h + 4), 3, 3));
        drawingContext.DrawRectangle(tone.Base, null, body);
        drawingContext.DrawRectangle(tone.Motif, null, new Rect(0, 8, w, 2));
        drawingContext.DrawRectangle(tone.Motif, null, new Rect(0, h - 10, w, 2));

        // 둥근 책등의 빛과 그늘
        drawingContext.DrawRectangle(Light, null, new Rect(2, 0, 2, h));
        drawingContext.DrawRectangle(Shade, null, new Rect(w - 3, 0, 3, h));
        drawingContext.Pop();
        DrawTitle(drawingContext, tone.Ink, w, h);
    }

    private void DrawTitle(DrawingContext dc, Brush brush, double w, double h)
    {
        var y = Inset;
        var limit = h - Inset;
        foreach (var run in Runs(Title))
        {
            if (run == " ")
            {
                y += SpaceStep;
                continue;
            }

            var text = BookCloth.Text(this, run, FontSize, FontWeights.SemiBold, brush);
            var upright = IsUpright(run[0]);
            var step = upright ? CharStep : text.Width + 2;
            if (y + step > limit + 1)
            {
                // 다 들어가지 않으면 세로 줄임표로 끝냅니다.
                for (var i = 0; i < 3; i++)
                {
                    dc.DrawEllipse(brush, null, new Point(w / 2, Math.Min(y + 2, limit - 4) + (i * 4)), 1, 1);
                }

                return;
            }

            if (upright)
            {
                dc.DrawText(text, new Point((w - text.Width) / 2, y + ((CharStep - text.Height) / 2)));
            }
            else
            {
                dc.PushTransform(new RotateTransform(90, w / 2, y));
                dc.DrawText(text, new Point(w / 2, y - (text.Height / 2)));
                dc.Pop();
            }

            y += step;
        }
    }

    private double TitleLength()
        => Runs(Title).Sum(run => run == " " ? SpaceStep
            : IsUpright(run[0]) ? CharStep
            : BookCloth.Text(this, run, FontSize, FontWeights.SemiBold, Brushes.Black).Width + 2);

    /// <summary>세로로 세울 글자는 한 글자씩, 영문·숫자는 이어진 덩어리로 나눕니다.</summary>
    private static IEnumerable<string> Runs(string? title)
    {
        var text = title ?? string.Empty;
        for (var i = 0; i < text.Length;)
        {
            var start = i++;
            if (char.IsWhiteSpace(text[start]))
            {
                yield return " ";
                continue;
            }

            if (!IsUpright(text[start]))
            {
                while (i < text.Length && !char.IsWhiteSpace(text[i]) && !IsUpright(text[i]))
                {
                    i++;
                }
            }

            yield return text[start..i];
        }
    }

    /// <summary>한글·한자·가나는 세워서 씁니다.</summary>
    private static bool IsUpright(char c) => c is >= '\u1100' and <= '\u11FF' or >= '\u2E80' and <= '\uD7FF' or >= '\uF900' and <= '\uFAFF';

    private static DependencyProperty Register<T>(string name, T defaultValue)
        => DependencyProperty.Register(name, typeof(T), typeof(BookSpine),
            new FrameworkPropertyMetadata(defaultValue,
                FrameworkPropertyMetadataOptions.AffectsRender | FrameworkPropertyMetadataOptions.AffectsMeasure));
}
