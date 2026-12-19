using System.Diagnostics;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace ShanksitoTweaker.Ui;

internal static class W
{
    private static readonly Dictionary<(string, byte), SolidColorBrush> Tints = [];
    private static readonly Dictionary<string, Brush> EdgeFills = [];
    private static readonly CultureInfo French = CultureInfo.GetCultureInfo("fr-FR");

    public static Brush B(string key) => (Brush)Application.Current.Resources[key];

    public static Color C(string key) => (Color)Application.Current.Resources[key + "Color"];

    public static FontFamily F(string key) => (FontFamily)Application.Current.Resources[key];

    /// <summary>A theme color made see-through, built once per color and alpha.</summary>
    public static SolidColorBrush Tint(string key, byte alpha)
    {
        if (Tints.TryGetValue((key, alpha), out var brush)) return brush;
        var c = C(key);
        brush = new SolidColorBrush(Color.FromArgb(alpha, c.R, c.G, c.B));
        brush.Freeze();
        return Tints[(key, alpha)] = brush;
    }

    public static T With<T>(this T item, Action<T> configure)
    {
        configure(item);
        return item;
    }

    public static TextBlock Text(string text, double size = 13, string color = "Text", bool bold = false) => new()
    {
        Text = text,
        FontSize = size,
        Foreground = B(color),
        FontWeight = bold ? FontWeights.SemiBold : FontWeights.Normal,
        TextWrapping = TextWrapping.Wrap,
    };

    /// <summary>Titles and figures: Bahnschrift reads like a scoreboard.</summary>
    public static TextBlock Display(string text, double size, string color = "Text") => new()
    {
        Text = text,
        FontSize = size,
        Foreground = B(color),
        FontFamily = F("DisplayFont"),
        FontWeight = FontWeights.SemiBold,
        TextWrapping = TextWrapping.Wrap,
    };

    /// <summary>Small upper-case caption, for section names and tile labels.</summary>
    public static TextBlock Label(string text, string color = "Muted", double size = 11.5) => new()
    {
        Text = text.ToUpper(French),
        FontSize = size,
        Foreground = B(color),
        FontFamily = F("LabelFont"),
        FontWeight = FontWeights.SemiBold,
        TextWrapping = TextWrapping.Wrap,
    };

    /// <summary>Line icon by Tabler name (or a legacy Segoe glyph, mapped).</summary>
    public static FrameworkElement Icon(string icon, double size = 15, string color = "Muted") => Icons.Create(icon, size, B(color));

    public static FrameworkElement Icon(string icon, double size, Brush brush) => Icons.Create(icon, size, brush);

    /// <summary>Round tinted badge holding an icon, ringed in its color like a neon tube.</summary>
    public static Border Badge(string glyph, string color, double size = 32) => new()
    {
        Width = size,
        Height = size,
        CornerRadius = new CornerRadius(size / 2),
        Background = Tint(color, 0x1F),
        BorderBrush = Tint(color, 0x70),
        BorderThickness = new Thickness(1),
        VerticalAlignment = VerticalAlignment.Center,
        Child = Icon(glyph, size * 0.5, color).With(i => i.HorizontalAlignment = HorizontalAlignment.Center),
    };

    public static FrameworkElement Heading(string text)
    {
        var grid = new Grid { Margin = new Thickness(0, 20, 0, 10) };
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        grid.ColumnDefinitions.Add(new ColumnDefinition());
        grid.Children.Add(Label(text).With(t => t.VerticalAlignment = VerticalAlignment.Center));
        var rule = new Border { Height = 1, Background = B("Line"), Margin = new Thickness(12, 1, 0, 0), VerticalAlignment = VerticalAlignment.Center };
        Grid.SetColumn(rule, 1);
        grid.Children.Add(rule);
        return grid;
    }

    private static Brush EdgeFill(string edge)
    {
        if (EdgeFills.TryGetValue(edge, out var brush)) return brush;
        var tint = C(edge);
        var panel = C("Panel");
        var fill = new LinearGradientBrush(
            [new GradientStop(Color.FromArgb(0xFF, Mix(tint.R, panel.R), Mix(tint.G, panel.G), Mix(tint.B, panel.B)), 0), new GradientStop(panel, 0.55)],
            new Point(0, 0), new Point(1, 0.4));
        fill.Freeze();
        return EdgeFills[edge] = fill;

        // 12 % of the status color over the card color.
        static byte Mix(byte a, byte b) => (byte)(a * 0.12 + b * 0.88);
    }

    /// <summary>Card surface. A status color tints the card instead of a hard side bar.</summary>
    public static Border Card(UIElement child, string? edge = null)
    {
        var card = new Border
        {
            Background = edge is null ? B("Panel") : EdgeFill(edge),
            BorderBrush = edge is null ? B("Line") : Tint(edge, 0x55),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(12),
            Padding = new Thickness(18, 14, 18, 14),
            Margin = new Thickness(0, 0, 0, 10),
            Child = child,
        };
        Motion.HoverEdge(card);
        return card;
    }

    public static StackPanel Page(string title, string? intro = null)
    {
        var page = new StackPanel();
        page.Children.Add(Display(title, 30).With(t => t.Margin = new Thickness(0, 4, 0, 6)));
        if (intro is not null)
            page.Children.Add(Text(intro, 13.5, "Muted").With(t =>
            {
                t.Margin = new Thickness(0, 0, 0, 20);
                t.MaxWidth = 860;
                t.HorizontalAlignment = HorizontalAlignment.Left;
                t.LineHeight = 20;
            }));
        return page;
    }

    public static Button Btn(string label, Action click, bool primary = false, string? icon = null)
    {
        var button = new Button { Margin = new Thickness(0, 0, 8, 8) };
        button.Content = icon is null ? label : IconLabel(icon, label);
        if (primary) button.Style = (Style)Application.Current.Resources["Primary"];
        button.Click += (_, _) => click();
        return button;
    }

    /// <summary>Low-key button for actions inside a card.</summary>
    public static Button Ghost(string label, Action click, string? icon = null)
    {
        var button = Btn(label, click, false, icon);
        button.Style = (Style)Application.Current.Resources["Ghost"];
        button.Margin = new Thickness(8, 0, 0, 0);
        button.VerticalAlignment = VerticalAlignment.Center;
        return button;
    }

    private static StackPanel IconLabel(string icon, string label)
    {
        var row = new StackPanel { Orientation = Orientation.Horizontal };
        row.Children.Add(Icons.Create(icon, 16).With(i => i.Margin = new Thickness(0, 0, 8, 0)));
        row.Children.Add(new TextBlock { Text = label, VerticalAlignment = VerticalAlignment.Center });
        return row;
    }

    public static WrapPanel Toolbar(params UIElement[] items)
    {
        var bar = new WrapPanel { Margin = new Thickness(0, 0, 0, 10) };
        foreach (var item in items) bar.Children.Add(item);
        return bar;
    }

    public static Border Pill(string text, string color) => new()
    {
        Background = Tint(color, 0x24),
        CornerRadius = new CornerRadius(10),
        Padding = new Thickness(8, 2, 8, 3),
        Margin = new Thickness(8, 1, 0, 0),
        VerticalAlignment = VerticalAlignment.Center,
        Child = Text(text, 11, color, true).With(t => t.TextWrapping = TextWrapping.NoWrap),
    };

    /// <summary>Outlined chip, for facts about the PC.</summary>
    public static Border Chip(string glyph, string text) => new()
    {
        Background = B("Panel"),
        BorderBrush = B("Line"),
        BorderThickness = new Thickness(1),
        CornerRadius = new CornerRadius(9),
        Padding = new Thickness(10, 5, 12, 6),
        Margin = new Thickness(0, 0, 8, 8),
        Child = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Children =
            {
                Icon(glyph, 15, "Neon").With(i => i.Margin = new Thickness(0, 0, 8, 0)),
                Text(text, 12.5, "Muted").With(t => t.TextWrapping = TextWrapping.NoWrap),
            },
        },
    };

    public static Border Tile(string label, string value, string color = "Text", string? sub = null)
    {
        var stack = new StackPanel();
        stack.Children.Add(Label(label));
        stack.Children.Add(Motion.CountUp(Display(value, 28, color).With(t => t.Margin = new Thickness(0, 6, 0, 0))));
        if (sub is not null) stack.Children.Add(Text(sub, 12, "Muted").With(t => t.Margin = new Thickness(0, 2, 0, 0)));
        return Card(stack).With(c => c.Margin = new Thickness(0, 0, 10, 10));
    }

    public static StackPanel Line(string title, string detail)
    {
        var stack = new StackPanel();
        stack.Children.Add(Text(title, 14.5, "Text", true));
        stack.Children.Add(Text(detail, 12.5, "Muted").With(t =>
        {
            t.Margin = new Thickness(0, 3, 0, 0);
            t.LineHeight = 18;
        }));
        return stack;
    }

    public static Toggle Switch(bool on) => new() { IsChecked = on };

    public static void Open(string target) => Process.Start(new ProcessStartInfo(target) { UseShellExecute = true });

    public static string Size(long bytes) => bytes >= 1L << 30 ? $"{bytes / (double)(1L << 30):0.0} Go" : $"{bytes / (double)(1L << 20):0} Mo";

    /// <summary>Horizontal bar split by share, for frame-rate buckets.</summary>
    public static Border StackBar(params (double Value, string Color)[] parts)
    {
        var grid = new Grid();
        var track = new Border { Height = 10, CornerRadius = new CornerRadius(5), Background = B("Raised"), Child = grid, ClipToBounds = true };
        var total = parts.Sum(p => p.Value);
        if (total <= 0) return track;
        var column = 0;
        foreach (var (value, color) in parts)
        {
            if (value <= 0) continue;
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(value, GridUnitType.Star) });
            var bar = new Border { Background = B(color), Margin = new Thickness(0, 0, 2, 0), CornerRadius = new CornerRadius(5) };
            Grid.SetColumn(bar, column++);
            grid.Children.Add(bar);
        }
        return track;
    }

    /// <summary>Placeholder shown while the PC is scanned. One shared brush pulses, whatever the number of blocks.</summary>
    public static StackPanel Skeleton(Brush pulse)
    {
        Border Block(double height, double width = double.NaN, double bottom = 10) => new()
        {
            Height = height, Width = width, CornerRadius = new CornerRadius(12), Background = pulse,
            HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(0, 0, 10, bottom),
        };

        var page = new StackPanel();
        page.Children.Add(Block(34, 280, 8));
        page.Children.Add(Block(14, 520, 24));
        var tiles = new UniformGrid { Columns = 4 };
        for (var i = 0; i < 4; i++) tiles.Children.Add(Block(96).With(b => b.HorizontalAlignment = HorizontalAlignment.Stretch));
        page.Children.Add(tiles);
        for (var i = 0; i < 4; i++) page.Children.Add(Block(64).With(b => b.HorizontalAlignment = HorizontalAlignment.Stretch));
        page.Children.Add(Text("Analyse du PC…", 13, "Muted").With(t => t.Margin = new Thickness(2, 6, 0, 0)));
        return page;
    }
}

/// <summary>
/// Every animation in the app goes through here. They only touch opacity, transforms and brush colors,
/// which WPF composes without a new layout pass, and they are all short: nothing keeps ticking at rest.
/// </summary>
internal static class Motion
{
    private static readonly DependencyProperty BaseEdgeProperty =
        DependencyProperty.RegisterAttached("BaseEdge", typeof(Color?), typeof(Motion));

    public static readonly IEasingFunction Out = Frozen(new CubicEase { EasingMode = EasingMode.EaseOut });
    public static readonly IEasingFunction Spring = Frozen(new BackEase { EasingMode = EasingMode.EaseOut, Amplitude = 0.35 });

    public static readonly Duration Fast = new(TimeSpan.FromMilliseconds(170));
    public static readonly Duration Normal = new(TimeSpan.FromMilliseconds(280));

    /// <summary>Off for still renders, and when Windows itself is told to skip animations.</summary>
    public static bool Enabled => Shell.Animate && SystemParameters.ClientAreaAnimation && RenderCapability.Tier > 0;

    private static IEasingFunction Frozen(EasingFunctionBase ease)
    {
        ease.Freeze();
        return ease;
    }

    /// <summary>Fades and lifts an element into place, after an optional delay.</summary>
    public static void Enter(UIElement element, double delayMs = 0, double lift = 12)
    {
        if (!Enabled) return;
        var shift = new TranslateTransform(0, lift);
        element.RenderTransform = shift;
        element.Opacity = 0;
        var begin = TimeSpan.FromMilliseconds(delayMs);
        element.BeginAnimation(UIElement.OpacityProperty, new DoubleAnimation(1, Normal) { BeginTime = begin, EasingFunction = Out });
        shift.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(0, Normal) { BeginTime = begin, EasingFunction = Out });
    }

    /// <summary>Under the mouse a card lifts a little and its edge lights up neon. The brush is only made animatable once hovered.</summary>
    public static void HoverEdge(Border border)
    {
        if (!Enabled) return;
        border.MouseEnter += (_, _) => Edge(border, true);
        border.MouseLeave += (_, _) => Edge(border, false);
    }

    private static void Edge(Border border, bool on)
    {
        if (border.GetValue(BaseEdgeProperty) is not Color rest)
        {
            if (border.BorderBrush is not SolidColorBrush current) return;
            rest = current.Color;
            border.SetValue(BaseEdgeProperty, rest);
            border.BorderBrush = new SolidColorBrush(rest);
        }
        var neon = W.C("Neon");
        var lit = rest.A == 0xFF ? Color.FromArgb(0x99, neon.R, neon.G, neon.B) : Color.FromArgb((byte)Math.Min(255, rest.A * 2), rest.R, rest.G, rest.B);
        ((SolidColorBrush)border.BorderBrush).BeginAnimation(SolidColorBrush.ColorProperty, new ColorAnimation(on ? lit : rest, Fast));
        // The entrance animation may already own a translate transform: the lift reuses it.
        if (border.RenderTransform is not TranslateTransform shift)
            border.RenderTransform = shift = new TranslateTransform();
        shift.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(on ? -3 : 0, Fast) { EasingFunction = Out });
    }

    private static readonly DependencyProperty CountProperty = DependencyProperty.RegisterAttached("Count", typeof(double), typeof(Motion),
        new PropertyMetadata(0.0, (d, e) =>
        {
            if (d is TextBlock t && t.Tag is (string prefix, string suffix)) t.Text = prefix + Math.Round((double)e.NewValue).ToString("0") + suffix;
        }));

    /// <summary>A figure that runs up to its value when it appears ("240 / 240 Hz" counts the first number). A still render keeps the final text.</summary>
    public static TextBlock CountUp(TextBlock block)
    {
        if (!Enabled) return block;
        var match = System.Text.RegularExpressions.Regex.Match(block.Text, @"^(\D*)(\d{1,5})(.*)$");
        if (!match.Success) return block;
        var target = double.Parse(match.Groups[2].Value);
        if (target < 2) return block;
        block.Tag = (match.Groups[1].Value, match.Groups[3].Value);
        block.Loaded += (_, _) =>
            block.BeginAnimation(CountProperty, new DoubleAnimation(0, target, TimeSpan.FromMilliseconds(Math.Min(1100, 500 + target * 3))) { EasingFunction = Out });
        return block;
    }

    public static void FadeIn(UIElement element)
    {
        if (!Enabled) return;
        element.BeginAnimation(UIElement.OpacityProperty, new DoubleAnimation(0.25, 1, Normal) { EasingFunction = Out });
    }
}

/// <summary>On/off switch. The knob slides only when the value really changes, never when a page is built.</summary>
internal sealed class Toggle : CheckBox
{
    private const double Travel = 20;
    private TranslateTransform? _knob;
    private Border? _fill;
    private Border? _halo;

    public Toggle() => Style = (Style)Application.Current.Resources["Switch"];

    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        _fill = GetTemplateChild("Fill") as Border;
        _halo = GetTemplateChild("Halo") as Border;
        if (GetTemplateChild("Knob") is Border knob) knob.RenderTransform = _knob = new TranslateTransform();
        Sync(false);
    }

    protected override void OnChecked(RoutedEventArgs e)
    {
        base.OnChecked(e);
        Sync(true);
    }

    protected override void OnUnchecked(RoutedEventArgs e)
    {
        base.OnUnchecked(e);
        Sync(true);
    }

    private void Sync(bool animate)
    {
        if (_knob is null || _fill is null) return;
        var on = IsChecked == true;
        if (animate && IsLoaded && Motion.Enabled)
        {
            _knob.BeginAnimation(TranslateTransform.XProperty, new DoubleAnimation(on ? Travel : 0, Motion.Normal) { EasingFunction = Motion.Spring });
            _fill.BeginAnimation(OpacityProperty, new DoubleAnimation(on ? 1 : 0, Motion.Fast));
            // A short flare of the halo when it switches on, then it settles.
            _halo?.BeginAnimation(OpacityProperty, on
                ? new DoubleAnimationUsingKeyFrames { KeyFrames = { new LinearDoubleKeyFrame(1, KeyTime.FromPercent(0.35)), new LinearDoubleKeyFrame(0.55, KeyTime.FromPercent(1)) }, Duration = TimeSpan.FromMilliseconds(500) }
                : new DoubleAnimation(0, Motion.Fast));
            return;
        }
        _knob.BeginAnimation(TranslateTransform.XProperty, null);
        _fill.BeginAnimation(OpacityProperty, null);
        _halo?.BeginAnimation(OpacityProperty, null);
        _knob.X = on ? Travel : 0;
        _fill.Opacity = on ? 1 : 0;
        if (_halo is not null) _halo.Opacity = on ? 0.55 : 0;
    }
}

/// <summary>Line chart drawn directly, so it needs no chart library. It draws itself in from the left once.</summary>
internal sealed class LineChart : FrameworkElement
{
    public static readonly DependencyProperty RevealProperty = DependencyProperty.Register(
        nameof(Reveal), typeof(double), typeof(LineChart), new FrameworkPropertyMetadata(1.0, FrameworkPropertyMetadataOptions.AffectsRender));

    private Pen? _grid, _line, _mark;
    private Brush? _area;

    public IReadOnlyList<double> Values { get; init; } = [];
    public IReadOnlyList<string> Labels { get; init; } = [];
    public ISet<int> Marks { get; init; } = new HashSet<int>();

    public double Reveal
    {
        get => (double)GetValue(RevealProperty);
        set => SetValue(RevealProperty, value);
    }

    public LineChart()
    {
        Loaded += (_, _) =>
        {
            if (Motion.Enabled) BeginAnimation(RevealProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(900)) { EasingFunction = Motion.Out });
        };
    }

    private FormattedText Label(string text, Brush brush) => new(text, CultureInfo.CurrentCulture, FlowDirection.LeftToRight,
        new Typeface(W.F("TextFont"), FontStyles.Normal, FontWeights.Normal, FontStretches.Normal), 11, brush, VisualTreeHelper.GetDpi(this).PixelsPerDip);

    private static T Frozen<T>(T item) where T : Freezable
    {
        item.Freeze();
        return item;
    }

    protected override void OnRender(DrawingContext dc)
    {
        var (width, height) = (ActualWidth, ActualHeight);
        if (Values.Count == 0 || width < 40) return;
        const double left = 36, right = 14, top = 14, bottom = 24;
        var min = Math.Floor(Values.Min() * 0.9 / 10) * 10;
        var max = Math.Ceiling(Values.Max() * 1.05 / 10) * 10;
        if (max - min < 10) max = min + 10;

        double X(int i) => Values.Count == 1 ? left : left + i * (width - left - right) / (Values.Count - 1);
        double Y(double v) => top + (max - v) / (max - min) * (height - top - bottom);

        _grid ??= Frozen(new Pen(W.Tint("LineHi", 0x70), 1) { DashStyle = Frozen(new DashStyle([2, 4], 0)) });
        _mark ??= Frozen(new Pen(W.Tint("Warn", 0xB0), 1) { DashStyle = DashStyles.Dash });
        _line ??= Frozen(new Pen(W.B("AccentGradient"), 2.5) { LineJoin = PenLineJoin.Round, StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round });
        _area ??= Frozen(new LinearGradientBrush(W.Tint("Accent", 0x50).Color, W.Tint("Accent", 0x00).Color, 90));

        var muted = W.B("Faint");
        foreach (var step in new[] { 0.0, 0.5, 1.0 })
        {
            var value = min + (max - min) * step;
            dc.DrawLine(_grid, new Point(left, Y(value)), new Point(width - right, Y(value)));
            dc.DrawText(Label($"{value:0}", muted), new Point(2, Y(value) - 8));
        }
        foreach (var i in Marks.Where(m => m < Values.Count))
            dc.DrawLine(_mark, new Point(X(i), top), new Point(X(i), height - bottom));

        // Smooth curve through every point (Catmull-Rom turned into Béziers).
        var points = Values.Select((v, i) => new Point(X(i), Y(v))).ToList();
        var line = new StreamGeometry();
        var area = new StreamGeometry();
        foreach (var (geometry, closed) in new[] { (line, false), (area, true) })
        {
            using var context = geometry.Open();
            context.BeginFigure(closed ? new Point(points[0].X, height - bottom) : points[0], closed, closed);
            if (closed) context.LineTo(points[0], false, false);
            for (var i = 0; i < points.Count - 1; i++)
            {
                var p0 = points[Math.Max(0, i - 1)];
                var p1 = points[i];
                var p2 = points[i + 1];
                var p3 = points[Math.Min(points.Count - 1, i + 2)];
                context.BezierTo(new Point(p1.X + (p2.X - p0.X) / 6, p1.Y + (p2.Y - p0.Y) / 6),
                    new Point(p2.X - (p3.X - p1.X) / 6, p2.Y - (p3.Y - p1.Y) / 6), p2, true, true);
            }
            if (closed) context.LineTo(new Point(points[^1].X, height - bottom), false, false);
        }
        line.Freeze();
        area.Freeze();

        dc.PushClip(new RectangleGeometry(new Rect(0, 0, left + (width - left) * Reveal, height)));
        dc.DrawGeometry(_area, null, area);
        dc.DrawGeometry(null, _line, line);
        var panel = W.B("Panel");
        var accent = W.B("Accent");
        var dot = new Pen(accent, 2);
        for (var i = 0; i < points.Count; i++)
        {
            var last = i == points.Count - 1;
            if (last) dc.DrawEllipse(W.Tint("Accent", 0x40), null, points[i], 8, 8);
            dc.DrawEllipse(last ? accent : panel, dot, points[i], 3.5, 3.5);
        }
        dc.Pop();

        var every = Math.Max(1, Values.Count / 8);
        for (var i = 0; i < Values.Count; i++)
        {
            if (i >= Labels.Count || (i % every != 0 && i != Values.Count - 1)) continue;
            var text = Label(Labels[i], muted);
            dc.DrawText(text, new Point(Math.Clamp(X(i) - text.Width / 2, 0, width - text.Width), height - 16));
        }
    }
}

/// <summary>Configuration score. The arc and the number count up together, once, when the dashboard opens.</summary>
internal sealed class ScoreRing : FrameworkElement
{
    public static readonly DependencyProperty ProgressProperty = DependencyProperty.Register(
        nameof(Progress), typeof(double), typeof(ScoreRing), new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.AffectsRender));

    private readonly int _score;

    public ScoreRing(int score)
    {
        _score = Math.Clamp(score, 0, 100);
        // A still render (no window, no Loaded) shows the final value.
        Progress = _score;
        Loaded += (_, _) =>
        {
            if (Motion.Enabled) BeginAnimation(ProgressProperty, new DoubleAnimation(0, _score, TimeSpan.FromMilliseconds(1100)) { EasingFunction = Motion.Out });
        };
    }

    public double Progress
    {
        get => (double)GetValue(ProgressProperty);
        set => SetValue(ProgressProperty, value);
    }

    protected override void OnRender(DrawingContext dc)
    {
        var center = new Point(ActualWidth / 2, ActualHeight / 2);
        var radius = Math.Min(ActualWidth, ActualHeight) / 2 - 12;
        if (radius <= 0) return;
        var (from, to) = _score >= 80 ? ("Good", "Info") : _score >= 55 ? ("Warn", "Accent2") : ("Accent", "Accent2");
        dc.DrawEllipse(null, new Pen(W.B("Raised"), 11), center, radius, radius);

        var sweep = Math.Clamp(Progress, 0, 100) * 3.6;
        if (sweep > 0.5)
        {
            var stroke = new LinearGradientBrush(W.C(from), W.C(to), 45);
            stroke.Freeze();
            Geometry arc;
            if (sweep >= 359.9)
            {
                arc = new EllipseGeometry(center, radius, radius);
            }
            else
            {
                var angle = (sweep - 90) * Math.PI / 180;
                var geometry = new StreamGeometry();
                using (var context = geometry.Open())
                {
                    context.BeginFigure(new Point(center.X, center.Y - radius), false, false);
                    context.ArcTo(new Point(center.X + radius * Math.Cos(angle), center.Y + radius * Math.Sin(angle)),
                        new Size(radius, radius), 0, sweep > 180, SweepDirection.Clockwise, true, false);
                }
                arc = geometry;
            }
            arc.Freeze();
            // A wide, faint copy under the arc reads as a glow, without a shader effect.
            dc.DrawGeometry(null, new Pen(W.Tint(from, 0x30), 20) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round }, arc);
            dc.DrawGeometry(null, new Pen(stroke, 11) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round }, arc);
        }

        var pixels = VisualTreeHelper.GetDpi(this).PixelsPerDip;
        var display = new Typeface(W.F("DisplayFont"), FontStyles.Normal, FontWeights.SemiBold, FontStretches.Normal);
        var number = new FormattedText(Math.Round(Progress).ToString("0"), CultureInfo.CurrentCulture, FlowDirection.LeftToRight, display, 42, W.B("Text"), pixels);
        var unit = new FormattedText("/ 100", CultureInfo.CurrentCulture, FlowDirection.LeftToRight, display, 12, W.B("Faint"), pixels);
        dc.DrawText(number, new Point(center.X - number.Width / 2, center.Y - number.Height / 2 - 6));
        dc.DrawText(unit, new Point(center.X - unit.Width / 2, center.Y + number.Height / 2 - 10));
    }
}
