using System.Globalization;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace ShanksitoPromo;

/// <summary>Easing curves. Every animation is a pure function of time, so any frame renders on its own.</summary>
public static class Ease
{
    public static double Clamp(double x) => x < 0 ? 0 : x > 1 ? 1 : x;
    public static double Span(double t, double start, double length) => Clamp((t - start) / length);
    public static double Lerp(double a, double b, double t) => a + (b - a) * t;
    public static double OutCubic(double t) => 1 - Math.Pow(1 - Clamp(t), 3);
    public static double OutQuint(double t) => 1 - Math.Pow(1 - Clamp(t), 5);
    public static double InCubic(double t) => Math.Pow(Clamp(t), 3);
    public static double InOutCubic(double t)
    {
        t = Clamp(t);
        return t < 0.5 ? 4 * t * t * t : 1 - Math.Pow(-2 * t + 2, 3) / 2;
    }
    public static double OutExpo(double t) => t >= 1 ? 1 : 1 - Math.Pow(2, -10 * Clamp(t));
    public static double OutBack(double t, double s = 1.70158)
    {
        t = Clamp(t) - 1;
        return t * t * ((s + 1) * t + s) + 1;
    }
    public static double OutElastic(double t)
    {
        t = Clamp(t);
        if (t is 0 or 1) return t;
        return Math.Pow(2, -10 * t) * Math.Sin((t * 10 - 0.75) * (2 * Math.PI / 3)) + 1;
    }
    /// <summary>Rises then falls back: 0 → 1 → 0 across the span.</summary>
    public static double Bump(double t) => Math.Sin(Math.PI * Clamp(t));
}

public static class Palette
{
    public static readonly Color Bg = Hex("#07090D");
    public static readonly Color Panel = Hex("#121721");
    public static readonly Color Raised = Hex("#1A2030");
    public static readonly Color Line = Hex("#2A3344");
    public static readonly Color Text = Hex("#EEF2F8");
    public static readonly Color Muted = Hex("#8B97AA");
    public static readonly Color Accent = Hex("#FF4D5E");
    public static readonly Color Accent2 = Hex("#FF8A3D");
    public static readonly Color Good = Hex("#34D399");
    public static readonly Color Warn = Hex("#FBBF24");
    public static readonly Color Info = Hex("#60A5FA");
    public static readonly Color Violet = Hex("#A78BFA");

    public static Color Hex(string hex) => (Color)ColorConverter.ConvertFromString(hex);

    public static Color A(Color c, double alpha) => Color.FromArgb((byte)Math.Clamp(alpha * 255, 0, 255), c.R, c.G, c.B);

    public static Color Mix(Color a, Color b, double t)
    {
        t = Ease.Clamp(t);
        return Color.FromArgb((byte)Ease.Lerp(a.A, b.A, t), (byte)Ease.Lerp(a.R, b.R, t), (byte)Ease.Lerp(a.G, b.G, t), (byte)Ease.Lerp(a.B, b.B, t));
    }
}

/// <summary>Drawing helpers for one frame. Transforms are pushed with using blocks.</summary>
public sealed class Gfx
{
    private static readonly Dictionary<uint, SolidColorBrush> Solids = [];
    public static readonly Typeface Display = new(new FontFamily("Bahnschrift"), FontStyles.Normal, FontWeights.Bold, FontStretches.Normal);
    public static readonly Typeface DisplaySemi = new(new FontFamily("Bahnschrift"), FontStyles.Normal, FontWeights.SemiBold, FontStretches.Normal);
    public static readonly Typeface Condensed = new(new FontFamily("Bahnschrift SemiCondensed"), FontStyles.Normal, FontWeights.SemiBold, FontStretches.Normal);
    public static readonly Typeface Body = new(new FontFamily("Segoe UI Variable Text, Segoe UI"), FontStyles.Normal, FontWeights.Normal, FontStretches.Normal);
    public static readonly Typeface BodyBold = new(new FontFamily("Segoe UI Variable Text, Segoe UI"), FontStyles.Normal, FontWeights.SemiBold, FontStretches.Normal);
    public static readonly Typeface Icons = new(new FontFamily("Segoe Fluent Icons, Segoe MDL2 Assets"), FontStyles.Normal, FontWeights.Normal, FontStretches.Normal);

    public DrawingContext Dc { get; }
    public double W { get; }
    public double H { get; }
    public double T { get; }
    /// <summary>Base unit: 1 % of the short side, so both formats share one layout scale.</summary>
    public double U { get; }

    public Gfx(DrawingContext dc, double w, double h, double t)
    {
        Dc = dc;
        W = w;
        H = h;
        T = t;
        U = Math.Min(w, h) / 100;
    }

    public static SolidColorBrush Solid(Color c)
    {
        var key = (uint)(c.A << 24 | c.R << 16 | c.G << 8 | c.B);
        if (Solids.TryGetValue(key, out var brush)) return brush;
        brush = new SolidColorBrush(c);
        brush.Freeze();
        return Solids[key] = brush;
    }

    public static LinearGradientBrush Gradient(Color a, Color b, double angle = 0)
    {
        var brush = new LinearGradientBrush(a, b, angle);
        brush.Freeze();
        return brush;
    }

    public static readonly LinearGradientBrush Brand = Gradient(Palette.Accent, Palette.Accent2, 0);
    public static readonly LinearGradientBrush BrandDiagonal = Gradient(Palette.Accent, Palette.Accent2, 45);

    // ---------- transforms ----------

    public sealed class Layer(DrawingContext dc, int count) : IDisposable
    {
        public void Dispose()
        {
            for (var i = 0; i < count; i++) dc.Pop();
        }
    }

    /// <summary>Moves to (x, y), then scales and rotates around that point.</summary>
    public Layer At(double x, double y, double scale = 1, double rotate = 0, double opacity = 1)
    {
        var count = 0;
        if (opacity < 0.999)
        {
            Dc.PushOpacity(Math.Max(0, opacity));
            count++;
        }
        var m = Matrix.Identity;
        m.Scale(scale, scale);
        m.Rotate(rotate);
        m.Translate(x, y);
        Dc.PushTransform(new MatrixTransform(m));
        count++;
        return new Layer(Dc, count);
    }

    public Layer Opacity(double opacity)
    {
        Dc.PushOpacity(Math.Clamp(opacity, 0, 1));
        return new Layer(Dc, 1);
    }

    public Layer Clip(Rect rect, double radius = 0)
    {
        Dc.PushClip(new RectangleGeometry(rect, radius, radius));
        return new Layer(Dc, 1);
    }

    public Layer Skew(double x, double y, double angleX)
    {
        var m = Matrix.Identity;
        m.Translate(-x, -y);
        m.Skew(angleX, 0);
        m.Translate(x, y);
        Dc.PushTransform(new MatrixTransform(m));
        return new Layer(Dc, 1);
    }

    // ---------- text ----------

    private static FormattedText Format(string text, double size, Typeface face, Brush brush) =>
        new(text, CultureInfo.GetCultureInfo("fr-FR"), FlowDirection.LeftToRight, face, Math.Max(1, size), brush, 1.0);

    public static double Measure(string text, double size, Typeface face, double tracking = 0) =>
        Format(text, size, face, Brushes.White).WidthIncludingTrailingWhitespace + Math.Max(0, text.Length - 1) * tracking * size;

    /// <summary>Text as one geometry, its center on the origin. Tracking is extra space per letter, in ems.</summary>
    public static Geometry TextGeometry(string text, double size, Typeface face, double tracking = 0)
    {
        var group = new GeometryGroup { FillRule = FillRule.Nonzero };
        var width = Measure(text, size, face, tracking);
        var height = Format("Hg", size, face, Brushes.White).Height;
        if (tracking == 0)
        {
            group.Children.Add(Format(text, size, face, Brushes.White).BuildGeometry(new Point(-width / 2, -height / 2)));
        }
        else
        {
            var x = -width / 2;
            foreach (var ch in text)
            {
                var piece = Format(ch.ToString(), size, face, Brushes.White);
                group.Children.Add(piece.BuildGeometry(new Point(x, -height / 2)));
                x += piece.WidthIncludingTrailingWhitespace + tracking * size;
            }
        }
        group.Freeze();
        return group;
    }

    /// <summary>Centered text. Brush can be a gradient: it spans the text box.</summary>
    public void Text(string text, double x, double y, double size, Brush brush, Typeface? face = null, double tracking = 0, Pen? outline = null)
    {
        var geometry = TextGeometry(text, size, face ?? Display, tracking);
        using (At(x, y)) Dc.DrawGeometry(brush, outline, geometry);
    }

    /// <summary>Left-aligned text, vertically centered on y.</summary>
    public void TextLeft(string text, double x, double y, double size, Brush brush, Typeface? face = null, double tracking = 0)
    {
        var w = Measure(text, size, face ?? Display, tracking);
        Text(text, x + w / 2, y, size, brush, face, tracking);
    }

    /// <summary>Soft glow under a text: the same shape stroked wide and faint, no shader needed.</summary>
    public void GlowText(string text, double x, double y, double size, Color color, Typeface? face = null, double tracking = 0, double strength = 1)
    {
        var geometry = TextGeometry(text, size, face ?? Display, tracking);
        using (At(x, y))
        {
            foreach (var (width, alpha) in new[] { (size * 0.22, 0.05), (size * 0.12, 0.08), (size * 0.05, 0.12) })
                Dc.DrawGeometry(null, new Pen(Solid(Palette.A(color, alpha * strength)), width) { LineJoin = PenLineJoin.Round }, geometry);
        }
    }

    public void Icon(string glyph, double x, double y, double size, Brush brush) =>
        Text(glyph, x, y, size, brush, Icons);

    /// <summary>Wraps text into lines that fit a width.</summary>
    public static List<string> Wrap(string text, double size, Typeface face, double width)
    {
        var lines = new List<string>();
        var line = "";
        foreach (var word in text.Split(' '))
        {
            var next = line.Length == 0 ? word : line + " " + word;
            if (Measure(next, size, face) > width && line.Length > 0)
            {
                lines.Add(line);
                line = word;
            }
            else
            {
                line = next;
            }
        }
        if (line.Length > 0) lines.Add(line);
        // An empty bubble (typing not started) still has one line to size.
        if (lines.Count == 0) lines.Add("");
        return lines;
    }

    // ---------- shapes ----------

    public void Box(Rect rect, double radius, Brush? fill, Brush? stroke = null, double strokeWidth = 2) =>
        Dc.DrawRoundedRectangle(fill, stroke is null ? null : new Pen(stroke, strokeWidth), rect, radius, radius);

    public static Rect Centered(double x, double y, double w, double h) => new(x - w / 2, y - h / 2, w, h);

    /// <summary>Light blob: a radial gradient fading to nothing.</summary>
    public void Glow(double x, double y, double radius, Color color, double alpha)
    {
        if (alpha <= 0.002 || radius <= 0) return;
        var brush = new RadialGradientBrush(Palette.A(color, alpha), Palette.A(color, 0));
        brush.Freeze();
        Dc.DrawEllipse(brush, null, new Point(x, y), radius, radius);
    }

    public void Ring(double x, double y, double radius, double thickness, double progress, Brush brush, double startAngle = -90)
    {
        progress = Ease.Clamp(progress);
        if (progress <= 0.001) return;
        var pen = new Pen(brush, thickness) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round };
        if (progress >= 0.999)
        {
            Dc.DrawEllipse(null, pen, new Point(x, y), radius, radius);
            return;
        }
        var a0 = startAngle * Math.PI / 180;
        var a1 = (startAngle + 360 * progress) * Math.PI / 180;
        var geometry = new StreamGeometry();
        using (var c = geometry.Open())
        {
            c.BeginFigure(new Point(x + radius * Math.Cos(a0), y + radius * Math.Sin(a0)), false, false);
            c.ArcTo(new Point(x + radius * Math.Cos(a1), y + radius * Math.Sin(a1)), new Size(radius, radius), 0, progress > 0.5, SweepDirection.Clockwise, true, false);
        }
        geometry.Freeze();
        Dc.DrawGeometry(null, pen, geometry);
    }

    /// <summary>An already-sized picture, centered on (x, y), at its own pixel size.</summary>
    public void Picture(BitmapSource image, double x, double y) =>
        Dc.DrawImage(image, new Rect(x - image.PixelWidth / 2.0, y - image.PixelHeight / 2.0, image.PixelWidth, image.PixelHeight));

    public void Image(BitmapSource image, Rect dest, double radius = 0)
    {
        if (radius > 0)
        {
            using (Clip(dest, radius)) Dc.DrawImage(image, dest);
        }
        else
        {
            Dc.DrawImage(image, dest);
        }
    }

    /// <summary>Brand logo: rounded gradient tile with the drop.</summary>
    public void Logo(double x, double y, double size, double opacity = 1)
    {
        using (Opacity(opacity))
        {
            var rect = Centered(x, y, size, size);
            Box(rect, size * 0.28, BrandDiagonal);
            var sheen = Gradient(Palette.A(Colors.White, 0.35), Palette.A(Colors.White, 0), 90);
            Box(rect, size * 0.28, null, sheen, Math.Max(1, size * 0.03));
            Icon("\uEB42", x, y + size * 0.02, size * 0.5, Brushes.White);
        }
    }

    /// <summary>On/off switch drawn like the app's own, knob position from 0 to 1.</summary>
    public void Switch(double x, double y, double height, double on)
    {
        var w = height * 1.85;
        var rect = Centered(x, y, w, height);
        Box(rect, height / 2, Solid(Palette.Mix(Palette.Raised, Palette.Good, on)), Solid(Palette.Mix(Palette.Line, Palette.Good, on)), height * 0.06);
        var travel = w - height;
        Dc.DrawEllipse(Brushes.White, null, new Point(rect.Left + height / 2 + travel * on, y), height * 0.38, height * 0.38);
    }
}

/// <summary>Seeded drifting specks: the same seed draws the same sky on every frame.</summary>
public sealed class Particles
{
    private readonly (double X, double Y, double Size, double Speed, double Phase, int Hue)[] _items;

    public Particles(int count, int seed)
    {
        var rng = new Random(seed);
        _items = Enumerable.Range(0, count).Select(_ => (rng.NextDouble(), rng.NextDouble(), 0.6 + rng.NextDouble() * 2.2, 0.02 + rng.NextDouble() * 0.06, rng.NextDouble() * Math.PI * 2, rng.Next(3))).ToArray();
    }

    public void Draw(Gfx g, double intensity = 1)
    {
        foreach (var (x, y, size, speed, phase, hue) in _items)
        {
            var py = (y - g.T * speed) % 1;
            if (py < 0) py += 1;
            var px = x + Math.Sin(g.T * 0.6 + phase) * 0.01;
            var color = hue switch { 0 => Palette.Accent, 1 => Palette.Accent2, _ => Palette.Info };
            var twinkle = 0.35 + 0.35 * Math.Sin(g.T * 2 + phase * 3);
            g.Dc.DrawEllipse(Gfx.Solid(Palette.A(color, twinkle * intensity)), null, new Point(px * g.W, py * g.H), size * g.U * 0.25, size * g.U * 0.25);
        }
    }
}
