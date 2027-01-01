using System.Windows;
using System.Windows.Media;

namespace MarkdownView.Views;

/// <summary>
/// Small vector flags for the language list. Windows can't show flag emoji, so they are drawn here.
/// Each flag is drawn on its own grid and then shown at a fixed 3:2 size.
/// </summary>
public static class Flags
{
    private static readonly Dictionary<string, DrawingImage> Cache = [];

    /// <summary>The flag for a language code, or null if there is none.</summary>
    public static ImageSource? For(string code)
    {
        if (Cache.TryGetValue(code, out var cached))
            return cached;

        DrawingGroup? drawing = code switch
        {
            "en" => UnionJack(),
            "da" => Nordic(37, 28, 12, 12, 4, "#C8102E", "#FFFFFF"),
            "sv" => Nordic(16, 10, 5, 4, 2, "#006AA7", "#FECC02"),
            "nb" => Norway(),
            "de" => Stripes(horizontal: true, "#000000", "#DD0000", "#FFCE00"),
            "nl" => Stripes(horizontal: true, "#AE1C28", "#FFFFFF", "#21468B"),
            "pl" => Stripes(horizontal: true, "#FFFFFF", "#DC143C"),
            "es" => Spain(),
            "fr" => Stripes(horizontal: false, "#002395", "#FFFFFF", "#ED2939"),
            "it" => Stripes(horizontal: false, "#009246", "#FFFFFF", "#CE2B37"),
            _ => null
        };
        if (drawing is null)
            return null;

        // A thin grey edge keeps white stripes visible on a white list.
        // The flag's own grid; a drawn stroke (the Union Jack's diagonals) would make Bounds too big.
        var bounds = code switch
        {
            "en" => new Rect(0, 0, 60, 30),
            "da" => new Rect(0, 0, 37, 28),
            "sv" => new Rect(0, 0, 16, 10),
            "nb" => new Rect(0, 0, 22, 16),
            _ => new Rect(0, 0, 3, 2)
        };
        drawing.Children.Add(new GeometryDrawing(null, new Pen(Brush("#40000000"), Math.Max(bounds.Width, bounds.Height) / 40),
            new RectangleGeometry(bounds)));
        drawing.ClipGeometry = new RectangleGeometry(bounds);
        drawing.Freeze();

        var image = new DrawingImage(drawing);
        image.Freeze();
        Cache[code] = image;
        return image;
    }

    private static SolidColorBrush Brush(string color)
    {
        var brush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(color));
        brush.Freeze();
        return brush;
    }

    private static void Rect(DrawingGroup group, string color, double x, double y, double width, double height) =>
        group.Children.Add(new GeometryDrawing(Brush(color), null, new RectangleGeometry(new Rect(x, y, width, height))));

    private static DrawingGroup Stripes(bool horizontal, params string[] colors)
    {
        var group = new DrawingGroup();
        for (int i = 0; i < colors.Length; i++)
        {
            if (horizontal)
                Rect(group, colors[i], 0, i * 2.0 / colors.Length, 3, 2.0 / colors.Length);
            else
                Rect(group, colors[i], i * 3.0 / colors.Length, 0, 3.0 / colors.Length, 2);
        }
        return group;
    }

    private static DrawingGroup Spain()
    {
        var group = new DrawingGroup();
        Rect(group, "#AA151B", 0, 0, 3, 2);
        Rect(group, "#F1BF00", 0, 0.5, 3, 1);
        return group;
    }

    /// <summary>A Scandinavian cross: <paramref name="x"/> and <paramref name="y"/> are where the bars start.</summary>
    private static DrawingGroup Nordic(double width, double height, double x, double y, double bar, string field, string cross)
    {
        var group = new DrawingGroup();
        Rect(group, field, 0, 0, width, height);
        Rect(group, cross, x, 0, bar, height);
        Rect(group, cross, 0, y, width, bar);
        return group;
    }

    private static DrawingGroup Norway()
    {
        var group = Nordic(22, 16, 6, 6, 4, "#BA0C2F", "#FFFFFF");
        Rect(group, "#00205B", 7, 0, 2, 16);
        Rect(group, "#00205B", 0, 7, 22, 2);
        return group;
    }

    private static DrawingGroup UnionJack()
    {
        var group = new DrawingGroup();
        Rect(group, "#012169", 0, 0, 60, 30);

        var diagonals = new GeometryGroup();
        diagonals.Children.Add(new LineGeometry(new Point(0, 0), new Point(60, 30)));
        diagonals.Children.Add(new LineGeometry(new Point(60, 0), new Point(0, 30)));
        group.Children.Add(new GeometryDrawing(null, new Pen(Brush("#FFFFFF"), 6), diagonals));
        group.Children.Add(new GeometryDrawing(null, new Pen(Brush("#C8102E"), 2), diagonals));

        Rect(group, "#FFFFFF", 25, 0, 10, 30);
        Rect(group, "#FFFFFF", 0, 10, 60, 10);
        Rect(group, "#C8102E", 27, 0, 6, 30);
        Rect(group, "#C8102E", 0, 12, 60, 6);
        return group;
    }
}
