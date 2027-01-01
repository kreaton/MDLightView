using System.Globalization;
using System.Windows;
using System.Windows.Media;

namespace MarkdownView.Views;

/// <summary>Icons Segoe Fluent Icons doesn't have, made from its glyphs.</summary>
public static class Icons
{
    /// <summary>
    /// Save: the Open icon (a page with an arrow pointing out) with its arrow badge turned
    /// around, so the arrow points into the page.
    /// </summary>
    public static Geometry Save { get; } = BuildSave();

    private static Geometry BuildSave()
    {
        const double em = 160;
        var typeface = new Typeface(new FontFamily("Segoe Fluent Icons, Segoe MDL2 Assets"), FontStyles.Normal,
            FontWeights.Normal, FontStretches.Normal);
        var text = new FormattedText("", CultureInfo.InvariantCulture, FlowDirection.LeftToRight, typeface, em,
            Brushes.Black, 1.0);
        var glyph = text.BuildGeometry(new Point(0, 0));
        var bounds = glyph.Bounds;
        if (bounds.IsEmpty)
            return Geometry.Empty;

        // The round arrow badge in the lower left, measured on the glyph (as fractions of its bounds).
        var center = new Point(bounds.Left + bounds.Width * 0.346, bounds.Top + bounds.Height * 0.694);
        double radius = bounds.Width * 0.36; // a little past the disc, inside the white ring around it
        var badge = new EllipseGeometry(center, radius, radius);

        var page = new CombinedGeometry(GeometryCombineMode.Exclude, glyph, badge);
        var arrow = new CombinedGeometry(GeometryCombineMode.Intersect, glyph, badge)
        {
            Transform = new RotateTransform(180, center.X, center.Y)
        };

        var result = new GeometryGroup { FillRule = FillRule.Nonzero };
        result.Children.Add(page.GetFlattenedPathGeometry());
        result.Children.Add(arrow.GetFlattenedPathGeometry());
        result.Freeze();
        return result;
    }
}
