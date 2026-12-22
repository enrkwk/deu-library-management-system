using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace LibrarySupport.App.Controls;

/// <summary>
/// 책 표지. 이미지가 있으면 이미지를, 없으면 ISBN으로 정한 색과 무늬 위에 제목·저자를 그립니다.
/// 폭이 좁으면(표 안의 작은 표지) 글자는 빼고 색과 무늬만 보여줍니다.
/// </summary>
public sealed class BookCover : FrameworkElement
{
    private const double MinWidthForText = 72;

    public static readonly DependencyProperty IsbnProperty = Register<string>(nameof(Isbn));
    public static readonly DependencyProperty TitleProperty = Register<string>(nameof(Title));
    public static readonly DependencyProperty AuthorProperty = Register<string>(nameof(Author));
    public static readonly DependencyProperty SourceProperty = Register<ImageSource>(nameof(Source));

    private static readonly SolidColorBrush Hinge = BookCloth.Brush("#1F000000");
    private static readonly SolidColorBrush HingeLight = BookCloth.Brush("#33FFFFFF");
    private static readonly SolidColorBrush Edge = BookCloth.Brush("#1A000000");

    public string? Isbn { get => (string?)GetValue(IsbnProperty); set => SetValue(IsbnProperty, value); }
    public string? Title { get => (string?)GetValue(TitleProperty); set => SetValue(TitleProperty, value); }
    public string? Author { get => (string?)GetValue(AuthorProperty); set => SetValue(AuthorProperty, value); }
    public ImageSource? Source { get => (ImageSource?)GetValue(SourceProperty); set => SetValue(SourceProperty, value); }

    protected override void OnRender(DrawingContext drawingContext)
    {
        ArgumentNullException.ThrowIfNull(drawingContext);
        double w = ActualWidth, h = ActualHeight;
        if (w <= 0 || h <= 0)
        {
            return;
        }

        var bounds = new Rect(0, 0, w, h);
        var radius = w < MinWidthForText ? 2 : 4;
        drawingContext.PushClip(new RectangleGeometry(bounds, radius, radius));

        if (Source is { Width: > 0, Height: > 0 } image && image is not BitmapSource { IsDownloading: true })
        {
            // 비율을 지키며 가득 채웁니다.
            var scale = Math.Max(w / image.Width, h / image.Height);
            double iw = image.Width * scale, ih = image.Height * scale;
            drawingContext.DrawImage(image, new Rect((w - iw) / 2, (h - ih) / 2, iw, ih));
        }
        else
        {
            DrawCloth(drawingContext, w, h);
        }

        drawingContext.DrawRoundedRectangle(null, new Pen(Edge, 1), new Rect(0.5, 0.5, w - 1, h - 1), radius, radius);
        drawingContext.Pop();
    }

    private void DrawCloth(DrawingContext dc, double w, double h)
    {
        var tone = BookCloth.ToneFor(Isbn);
        dc.DrawRectangle(tone.Base, null, new Rect(0, 0, w, h));
        DrawMotif(dc, tone.Motif, w, h);

        // 책등이 접히는 자리
        var hinge = Math.Max(2, Math.Round(w * 0.06));
        dc.DrawRectangle(Hinge, null, new Rect(0, 0, hinge, h));
        dc.DrawRectangle(HingeLight, null, new Rect(hinge, 0, 1, h));

        if (w < MinWidthForText)
        {
            return;
        }

        var left = hinge + (w * 0.09);
        var width = w - left - (w * 0.08);
        if (!string.IsNullOrWhiteSpace(Title))
        {
            var title = BookCloth.Text(this, Title.Trim(), w * 0.125, FontWeights.SemiBold, tone.Ink);
            title.MaxTextWidth = width;
            title.MaxLineCount = 4;
            title.LineHeight = w * 0.165;
            title.Trimming = TextTrimming.CharacterEllipsis;
            dc.DrawText(title, new Point(left, w * 0.1));
        }

        if (!string.IsNullOrWhiteSpace(Author))
        {
            var author = BookCloth.Text(this, Author.Trim(), Math.Max(11, w * 0.085), FontWeights.Medium, tone.Ink);
            author.MaxTextWidth = width;
            author.MaxLineCount = 1;
            author.Trimming = TextTrimming.CharacterEllipsis;
            dc.DrawText(author, new Point(left, h - author.Height - (w * 0.09)));
        }
    }

    /// <summary>제목(위)과 저자(아래) 사이를 채우는 단순한 도형 하나.</summary>
    private void DrawMotif(DrawingContext dc, Brush brush, double w, double h)
    {
        switch (BookCloth.Hash(Isbn) / 16 % BookCloth.MotifCount)
        {
            case 0: // 해
                dc.DrawEllipse(brush, null, new Point(w * 0.66, h * 0.62), w * 0.3, w * 0.3);
                break;
            case 1: // 언덕
                dc.DrawEllipse(brush, null, new Point(w * 0.85, h * 1.02), w * 0.75, w * 0.62);
                break;
            case 2: // 가로 띠
                for (var i = 0; i < 4; i++)
                {
                    dc.DrawRectangle(brush, null, new Rect(0, h * (0.5 + (i * 0.09)), w, h * 0.045));
                }

                break;
            case 3: // 동심원
                for (var i = 0; i < 3; i++)
                {
                    dc.DrawEllipse(null, new Pen(brush, w * 0.06), new Point(w, h * 0.66), w * (0.2 + (i * 0.17)), w * (0.2 + (i * 0.17)));
                }

                break;
            default: // 계단
                for (var i = 0; i < 4; i++)
                {
                    var top = h * (0.78 - (i * 0.1));
                    dc.DrawRectangle(brush, null, new Rect(w * (0.3 + (i * 0.175)), top, w * 0.176, h - top));
                }

                break;
        }
    }

    private static DependencyProperty Register<T>(string name)
        => DependencyProperty.Register(name, typeof(T), typeof(BookCover),
            new FrameworkPropertyMetadata(default(T), FrameworkPropertyMetadataOptions.AffectsRender));
}
