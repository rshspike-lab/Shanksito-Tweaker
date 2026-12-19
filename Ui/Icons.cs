using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using Path = System.Windows.Shapes.Path;

namespace ShanksitoTweaker.Ui;

/// <summary>Line icons drawn from Tabler path data, and the game logos shipped as resources.</summary>
internal static class Icons
{
    private static readonly Dictionary<string, Geometry> Shapes = [];
    private static readonly Dictionary<(string, double), Geometry> Sized = [];
    private static readonly Dictionary<string, BitmapImage?> Logos = [];

    /// <summary>Segoe glyphs the pages still pass, drawn with their Tabler counterpart.</summary>
    private static readonly Dictionary<string, string> Glyphs = new()
    {
        ["\uE73E"] = "check", ["\uE7BA"] = "alert-triangle", ["\uE946"] = "info-circle", ["\uE783"] = "alert-circle",
        ["\uE711"] = "x", ["\uE72A"] = "arrow-right", ["\uE896"] = "download", ["\uE895"] = "refresh", ["\uE8C8"] = "copy",
        ["\uE7EF"] = "shield-check", ["\uE950"] = "cpu", ["\uEEA1"] = "cpu-2", ["\uE964"] = "database", ["\uE7F4"] = "device-desktop",
        ["\uE839"] = "network", ["\uE701"] = "wifi", ["\uE768"] = "player-play", ["\uE945"] = "bolt", ["\uE9CA"] = "temperature",
        ["\uE9D9"] = "activity", ["\uE9D2"] = "trending-up", ["\uE7A7"] = "arrow-back-up", ["\uE74E"] = "device-floppy",
        ["\uE943"] = "code", ["\uE99A"] = "sparkles", ["\uE81C"] = "history", ["\uE8B7"] = "folder", ["\uE721"] = "search",
        ["\uE724"] = "send", ["\uEB42"] = "droplet", ["\uE70D"] = "chevron-down", ["\uE7FC"] = "device-gamepad-2",
        ["\uE790"] = "target", ["\uE81E"] = "stack-2", ["\uE7C1"] = "flag", ["\uE74D"] = "trash", ["\uE713"] = "settings",
        ["\uE7E8"] = "power", ["\uE912"] = "server-cog", ["\uE823"] = "calendar-time", ["\uE95E"] = "heart-rate-monitor",
        ["\uE80F"] = "layout-dashboard",
    };

    public static string Resolve(string key) => Glyphs.TryGetValue(key, out var name) ? name : key;

    public static bool Exists(string key) => IconData.Paths.ContainsKey(Resolve(key));

    /// <summary>The icon outline at a size, built once and frozen.</summary>
    public static Geometry Shape(string key, double size)
    {
        var name = Resolve(key);
        if (Sized.TryGetValue((name, size), out var sized)) return sized;
        if (!Shapes.TryGetValue(name, out var shape))
        {
            var group = new GeometryGroup();
            foreach (var d in IconData.Paths.TryGetValue(name, out var paths) ? paths : IconData.Paths["info-circle"])
                group.Children.Add(SvgPath.Parse(d));
            group.Freeze();
            Shapes[name] = shape = group;
        }
        var scaled = shape.Clone();
        scaled.Transform = new ScaleTransform(size / 24, size / 24);
        scaled.Freeze();
        return Sized[(name, size)] = scaled;
    }

    /// <summary>A stroked icon. Without a brush it takes the text color around it, so it follows hover and selection.</summary>
    public static Path Create(string key, double size, Brush? brush = null, double weight = 1.85)
    {
        var path = new Path
        {
            Data = Shape(key, size),
            Width = size,
            Height = size,
            StrokeThickness = Math.Clamp(weight * size / 24, 1.15, 2.6),
            StrokeLineJoin = PenLineJoin.Round,
            StrokeStartLineCap = PenLineCap.Round,
            StrokeEndLineCap = PenLineCap.Round,
            VerticalAlignment = VerticalAlignment.Center,
        };
        if (brush is not null) path.Stroke = brush;
        else path.SetBinding(System.Windows.Shapes.Shape.StrokeProperty, new Binding { Path = new PropertyPath(TextElement.ForegroundProperty), RelativeSource = RelativeSource.Self });
        return path;
    }

    /// <summary>Game logo shipped in the exe, or null when the game has none.</summary>
    public static BitmapImage? Logo(string game)
    {
        if (Logos.TryGetValue(game, out var cached)) return cached;
        BitmapImage? image = null;
        try
        {
            image = new BitmapImage();
            image.BeginInit();
            image.CacheOption = BitmapCacheOption.OnLoad;
            image.UriSource = new Uri($"pack://application:,,,/Assets/Games/{game}.png");
            image.EndInit();
            image.Freeze();
        }
        catch (Exception ex) when (ex is IOException or NotSupportedException)
        {
            image = null;
        }
        return Logos[game] = image;
    }

    /// <summary>A logo fitted in a box, or the game name in display type when there is no logo.</summary>
    public static FrameworkElement LogoBox(string game, string fallback, double maxWidth, double maxHeight)
    {
        if (Logo(game) is { } image)
        {
            var view = new Image { Source = image, Stretch = Stretch.Uniform, MaxWidth = maxWidth, MaxHeight = maxHeight, HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Center };
            RenderOptions.SetBitmapScalingMode(view, BitmapScalingMode.HighQuality);
            return view;
        }
        // No logo shipped: the name in display type, sized to the space the logo would take.
        // A long name shrinks to fit instead of being cut.
        var name = W.Display(fallback.ToUpperInvariant(), Math.Clamp(maxHeight * 0.42, 12, 38)).With(t => t.TextWrapping = TextWrapping.NoWrap);
        return new Viewbox
        {
            Child = name, Stretch = Stretch.Uniform, StretchDirection = StretchDirection.DownOnly,
            MaxWidth = maxWidth, MaxHeight = maxHeight, VerticalAlignment = VerticalAlignment.Center,
        };
    }
}

/// <summary>SVG path data to WPF geometry: absolute and relative M L H V C S Q T A Z, packed arc flags included.</summary>
internal static class SvgPath
{
    public static Geometry Parse(string data)
    {
        var geometry = new StreamGeometry();
        using (var c = geometry.Open())
        {
            var r = new Reader(data);
            var cur = new Point();
            var start = new Point();
            var lastControl = new Point();
            var lastCmd = ' ';
            var open = false;
            var cmd = ' ';
            while (r.More())
            {
                if (r.PeekCommand() is { } next) cmd = next;
                else if (cmd is 'M') cmd = 'L';
                else if (cmd is 'm') cmd = 'l';
                var rel = char.IsLower(cmd);
                var o = rel ? cur : new Point();
                switch (char.ToUpperInvariant(cmd))
                {
                    case 'M':
                        cur = new Point(o.X + r.Num(), o.Y + r.Num());
                        start = cur;
                        c.BeginFigure(cur, false, false);
                        open = true;
                        break;
                    case 'L':
                        cur = new Point(o.X + r.Num(), o.Y + r.Num());
                        Line(c, ref open, cur);
                        break;
                    case 'H':
                        cur = new Point((rel ? cur.X : 0) + r.Num(), cur.Y);
                        Line(c, ref open, cur);
                        break;
                    case 'V':
                        cur = new Point(cur.X, (rel ? cur.Y : 0) + r.Num());
                        Line(c, ref open, cur);
                        break;
                    case 'C':
                    {
                        var c1 = new Point(o.X + r.Num(), o.Y + r.Num());
                        var c2 = new Point(o.X + r.Num(), o.Y + r.Num());
                        cur = new Point(o.X + r.Num(), o.Y + r.Num());
                        c.BezierTo(c1, c2, cur, true, true);
                        lastControl = c2;
                        break;
                    }
                    case 'S':
                    {
                        var c1 = lastCmd is 'C' or 'S' ? new Point(2 * cur.X - lastControl.X, 2 * cur.Y - lastControl.Y) : cur;
                        var c2 = new Point(o.X + r.Num(), o.Y + r.Num());
                        cur = new Point(o.X + r.Num(), o.Y + r.Num());
                        c.BezierTo(c1, c2, cur, true, true);
                        lastControl = c2;
                        break;
                    }
                    case 'Q':
                    {
                        var q = new Point(o.X + r.Num(), o.Y + r.Num());
                        cur = new Point(o.X + r.Num(), o.Y + r.Num());
                        c.QuadraticBezierTo(q, cur, true, true);
                        lastControl = q;
                        break;
                    }
                    case 'T':
                    {
                        var q = lastCmd is 'Q' or 'T' ? new Point(2 * cur.X - lastControl.X, 2 * cur.Y - lastControl.Y) : cur;
                        cur = new Point(o.X + r.Num(), o.Y + r.Num());
                        c.QuadraticBezierTo(q, cur, true, true);
                        lastControl = q;
                        break;
                    }
                    case 'A':
                    {
                        var rx = r.Num();
                        var ry = r.Num();
                        var angle = r.Num();
                        var large = r.Flag();
                        var sweep = r.Flag();
                        cur = new Point(o.X + r.Num(), o.Y + r.Num());
                        c.ArcTo(cur, new Size(Math.Abs(rx), Math.Abs(ry)), angle, large, sweep ? SweepDirection.Clockwise : SweepDirection.Counterclockwise, true, true);
                        break;
                    }
                    case 'Z':
                        // Stream figures are closed at creation; a line back to the start draws the same outline.
                        if (cur != start) c.LineTo(start, true, true);
                        cur = start;
                        break;
                    default:
                        return Frozen(geometry);
                }
                lastCmd = char.ToUpperInvariant(cmd);
            }
        }
        return Frozen(geometry);
    }

    private static void Line(StreamGeometryContext c, ref bool open, Point to)
    {
        if (!open)
        {
            c.BeginFigure(to, false, false);
            open = true;
            return;
        }
        c.LineTo(to, true, true);
    }

    private static Geometry Frozen(StreamGeometry geometry)
    {
        geometry.Freeze();
        return geometry;
    }

    private sealed class Reader(string text)
    {
        private int _i;

        private void Skip()
        {
            while (_i < text.Length && (char.IsWhiteSpace(text[_i]) || text[_i] == ',')) _i++;
        }

        public bool More()
        {
            Skip();
            return _i < text.Length;
        }

        public char? PeekCommand()
        {
            Skip();
            if (_i < text.Length && char.IsLetter(text[_i]) && text[_i] is not ('e' or 'E')) return text[_i++];
            return null;
        }

        public double Num()
        {
            Skip();
            var from = _i;
            if (_i < text.Length && text[_i] is '-' or '+') _i++;
            var dot = false;
            while (_i < text.Length)
            {
                var ch = text[_i];
                if (char.IsDigit(ch)) _i++;
                else if (ch == '.' && !dot) { dot = true; _i++; }
                else if (ch is 'e' or 'E')
                {
                    _i++;
                    if (_i < text.Length && text[_i] is '-' or '+') _i++;
                }
                else break;
            }
            return double.Parse(text.AsSpan(from, _i - from), NumberStyles.Float, CultureInfo.InvariantCulture);
        }

        /// <summary>Arc flags are one digit each and may be packed: "011".</summary>
        public bool Flag()
        {
            Skip();
            return text[_i++] == '1';
        }
    }
}
