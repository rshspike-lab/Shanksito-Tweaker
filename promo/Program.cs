using System.Diagnostics;
using System.Globalization;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace ShanksitoPromo;

public interface IAd
{
    string Name { get; }
    int Width { get; }
    int Height { get; }
    /// <summary>Length in beats of the 128 BPM track.</summary>
    double Beats { get; }
    IReadOnlyList<Part> Music { get; }
    IEnumerable<SoundCue> Sounds { get; }
    void Draw(Gfx g);
}

/// <summary>How a game logo is inked so it reads on the dark background.</summary>
public enum Ink { Original, Tint, DarkToWhite }

/// <summary>App stills and game logos, loaded once and scaled down once, so frames only copy pixels.</summary>
public sealed class Assets(string dir)
{
    private readonly Dictionary<string, BitmapSource> _cache = [];

    private static readonly Dictionary<string, (string File, Ink Ink, Color Tint)> Logos = new()
    {
        ["valorant"] = ("valorant", Ink.Original, default),
        ["fortnite"] = ("fortnite", Ink.Tint, Colors.White),
        ["minecraft"] = ("minecraft", Ink.Original, default),
        ["roblox"] = ("roblox2", Ink.Tint, Colors.White),
        ["lol"] = ("lol", Ink.Original, default),
        ["cs2"] = ("cs2", Ink.Tint, Colors.White),
        ["rocketleague"] = ("rocketleague", Ink.DarkToWhite, default),
        ["apex"] = ("apex", Ink.Tint, Color.FromRgb(0xE8, 0x3A, 0x3A)),
    };

    private static BitmapImage Load(string file)
    {
        var source = new BitmapImage();
        source.BeginInit();
        source.CacheOption = BitmapCacheOption.OnLoad;
        source.UriSource = new Uri(file);
        source.EndInit();
        return source;
    }

    private static BitmapSource Scale(BitmapSource source, double scale)
    {
        var scaled = new WriteableBitmap(new TransformedBitmap(source, new ScaleTransform(scale, scale)));
        scaled.Freeze();
        return scaled;
    }

    public BitmapSource Get(string name, double width, Int32Rect? crop = null)
    {
        var key = $"{name}|{width}|{crop}";
        if (_cache.TryGetValue(key, out var image)) return image;
        var source = Load(Path.Combine(dir, "shots", name + ".png"));
        BitmapSource cut = crop is { } c ? new CroppedBitmap(source, c) : source;
        return _cache[key] = Scale(cut, width / cut.PixelWidth);
    }

    /// <summary>A game logo fitted in a box: empty margins trimmed, dark inks lifted for the night background.</summary>
    public BitmapSource Logo(string game, double maxWidth, double maxHeight)
    {
        var key = $"logo|{game}|{maxWidth}|{maxHeight}";
        if (_cache.TryGetValue(key, out var image)) return image;
        var (file, ink, tint) = Logos[game];
        var source = new FormatConvertedBitmap(Load(Path.Combine(dir, "logos", file + ".png")), PixelFormats.Bgra32, null, 0);
        int w = source.PixelWidth, h = source.PixelHeight;
        var px = new byte[w * h * 4];
        source.CopyPixels(px, w * 4, 0);
        int left = w, top = h, right = -1, bottom = -1;
        for (var y = 0; y < h; y++)
        {
            for (var x = 0; x < w; x++)
            {
                var i = (y * w + x) * 4;
                if (px[i + 3] < 8) continue;
                left = Math.Min(left, x);
                right = Math.Max(right, x);
                top = Math.Min(top, y);
                bottom = Math.Max(bottom, y);
                byte b = px[i], g = px[i + 1], r = px[i + 2];
                switch (ink)
                {
                    case Ink.Tint:
                        (px[i], px[i + 1], px[i + 2]) = (tint.B, tint.G, tint.R);
                        break;
                    case Ink.DarkToWhite:
                        var light = (0.299 * r + 0.587 * g + 0.114 * b) / 255;
                        var chroma = (Math.Max(r, Math.Max(g, b)) - Math.Min(r, Math.Min(g, b))) / 255.0;
                        if (light < 0.32 && chroma < 0.22) (px[i], px[i + 1], px[i + 2]) = (255, 255, 255);
                        break;
                }
            }
        }
        var inked = BitmapSource.Create(w, h, 96, 96, PixelFormats.Bgra32, null, px, w * 4);
        var trimmed = new CroppedBitmap(inked, new Int32Rect(left, top, right - left + 1, bottom - top + 1));
        var scale = Math.Min(maxWidth / trimmed.PixelWidth, maxHeight / trimmed.PixelHeight);
        return _cache[key] = Scale(trimmed, scale);
    }
}

public static class Program
{
    private const int Fps = 60;

    [STAThread]
    public static int Main(string[] args)
    {
        // ShanksitoPromo <assets> <out> <ffmpeg> [tiktok|youtube|all] [--stills 1.5,3,...]
        if (args.Length < 3)
        {
            Console.Error.WriteLine("usage: ShanksitoPromo <assets> <out> <ffmpeg> [tiktok|youtube|all] [--stills t1,t2]");
            return 2;
        }
        var assets = new Assets(args[0]);
        var outDir = args[1];
        if (args[2] == "--export-logos")
        {
            // Inked, trimmed logos for the app itself: ShanksitoPromo <assets> <out> --export-logos
            Directory.CreateDirectory(outDir);
            foreach (var game in new[] { "valorant", "fortnite", "minecraft", "roblox", "lol", "cs2", "rocketleague", "apex" })
            {
                var encoder = new PngBitmapEncoder();
                encoder.Frames.Add(BitmapFrame.Create(assets.Logo(game, 560, 220)));
                using var file = File.Create(Path.Combine(outDir, game + ".png"));
                encoder.Save(file);
            }
            Console.WriteLine("logos exported");
            return 0;
        }
        var ffmpeg = args[2];
        var which = args.Length > 3 ? args[3] : "all";
        var stills = args.Length > 5 && args[4] == "--stills"
            ? args[5].Split(',').Select(s => double.Parse(s, CultureInfo.InvariantCulture)).ToArray()
            : null;
        Directory.CreateDirectory(outDir);

        var ads = new List<IAd>();
        if (which is "tiktok" or "all") ads.Add(new TikTokAd(assets));
        if (which is "youtube" or "all") ads.Add(new YouTubeAd(assets));
        foreach (var ad in ads)
        {
            if (stills is not null) Stills(ad, stills, outDir);
            else Render(ad, outDir, ffmpeg);
        }
        return 0;
    }

    private static DrawingVisual Frame(IAd ad, double t)
    {
        var visual = new DrawingVisual();
        RenderOptions.SetBitmapScalingMode(visual, BitmapScalingMode.HighQuality);
        using (var dc = visual.RenderOpen()) ad.Draw(new Gfx(dc, ad.Width, ad.Height, t));
        return visual;
    }

    private static void Stills(IAd ad, double[] times, string outDir)
    {
        foreach (var t in times)
        {
            var bitmap = new RenderTargetBitmap(ad.Width, ad.Height, 96, 96, PixelFormats.Pbgra32);
            bitmap.Render(Frame(ad, t));
            var encoder = new PngBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(bitmap));
            using var file = File.Create(Path.Combine(outDir, $"{ad.Name}_{t.ToString("0.00", CultureInfo.InvariantCulture)}.png"));
            encoder.Save(file);
        }
        Console.WriteLine($"{ad.Name}: {times.Length} stills");
    }

    private static void Render(IAd ad, string outDir, string ffmpeg)
    {
        var seconds = ad.Beats * Synth.Beat;
        var wav = Path.Combine(outDir, ad.Name + ".wav");
        var clock = Stopwatch.StartNew();
        Synth.Render(wav, seconds, ad.Music, ad.Sounds);
        Console.WriteLine($"{ad.Name}: music {clock.Elapsed.TotalSeconds:0.0} s");

        var mp4 = Path.Combine(outDir, ad.Name + ".mp4");
        var encode = new ProcessStartInfo(ffmpeg,
            $"-y -hide_banner -loglevel error -f rawvideo -pixel_format bgra -video_size {ad.Width}x{ad.Height} -framerate {Fps} -i - " +
            $"-i \"{wav}\" -map 0:v -map 1:a -c:v libx264 -preset medium -crf 16 -pix_fmt yuv420p -profile:v high " +
            $"-c:a aac -b:a 192k -shortest -movflags +faststart \"{mp4}\"")
        {
            UseShellExecute = false,
            RedirectStandardInput = true,
            RedirectStandardError = true,
            CreateNoWindow = true,
        };
        using var process = Process.Start(encode)!;
        try { process.PriorityClass = ProcessPriorityClass.BelowNormal; } catch (InvalidOperationException) { }
        var errors = new System.Text.StringBuilder();
        process.ErrorDataReceived += (_, e) => { if (e.Data is not null) errors.AppendLine(e.Data); };
        process.BeginErrorReadLine();

        var frames = (int)Math.Round(seconds * Fps);
        var bitmap = new RenderTargetBitmap(ad.Width, ad.Height, 96, 96, PixelFormats.Pbgra32);
        var buffer = new byte[ad.Width * ad.Height * 4];
        var input = process.StandardInput.BaseStream;
        clock.Restart();
        for (var i = 0; i < frames; i++)
        {
            bitmap.Clear();
            bitmap.Render(Frame(ad, (double)i / Fps));
            bitmap.CopyPixels(buffer, ad.Width * 4, 0);
            input.Write(buffer);
            if (i % 300 == 0) Console.WriteLine($"{ad.Name}: {i}/{frames} frames, {clock.Elapsed.TotalSeconds:0} s");
        }
        input.Close();
        process.WaitForExit();
        Console.WriteLine($"{ad.Name}: {frames} frames in {clock.Elapsed.TotalSeconds:0} s, exit {process.ExitCode} {errors}");
        File.Delete(wav);
    }
}

/// <summary>Shared look: night background, moving light, a synthwave floor and drifting specks.</summary>
public static class Scene
{
    public static double B(double beats) => beats * Synth.Beat;

    public static void Backdrop(Gfx g, Particles particles, double energy = 1, Color? tint = null)
    {
        g.Dc.DrawRectangle(Gfx.Solid(Palette.Bg), null, new Rect(0, 0, g.W, g.H));
        var hue = tint ?? Palette.Accent;
        var pulse = 0.5 + 0.5 * Math.Pow(Math.Max(0, Math.Cos(Math.PI * 2 * (g.T / Synth.Beat))), 6);
        g.Glow(g.W * (0.2 + 0.08 * Math.Sin(g.T * 0.4)), g.H * (0.18 + 0.05 * Math.Cos(g.T * 0.3)), g.U * 85, hue, 0.22 * energy + 0.06 * pulse * energy);
        g.Glow(g.W * (0.85 + 0.05 * Math.Cos(g.T * 0.35)), g.H * (0.82 + 0.04 * Math.Sin(g.T * 0.5)), g.U * 80, Palette.Info, 0.13 * energy);
        Floor(g, energy);
        particles.Draw(g, 0.8 * energy);
    }

    /// <summary>Perspective grid scrolling toward the viewer, fading into the horizon.</summary>
    public static void Floor(Gfx g, double energy)
    {
        var horizon = g.H * (g.H > g.W ? 0.70 : 0.66);
        var cx = g.W / 2;
        var depth = g.H - horizon;
        var color = Palette.Accent;
        for (var k = -14; k <= 14; k++)
        {
            var x = cx + k * g.W * 0.12;
            var alpha = 0.10 * energy * (1 - Math.Abs(k) / 15.0);
            g.Dc.DrawLine(new Pen(Gfx.Solid(Palette.A(color, alpha)), 1.5), new Point(cx + k * g.W * 0.012, horizon), new Point(x, g.H));
        }
        var scroll = (g.T * 0.9) % 1;
        for (var j = 0; j < 14; j++)
        {
            var z = (j + scroll) / 14;
            var y = horizon + depth * z * z;
            var alpha = 0.12 * energy * z;
            g.Dc.DrawLine(new Pen(Gfx.Solid(Palette.A(color, alpha)), 1.5), new Point(0, y), new Point(g.W, y));
        }
        var fade = new LinearGradientBrush(Palette.A(Palette.Bg, 1), Palette.A(Palette.Bg, 0), 90);
        fade.Freeze();
        g.Dc.DrawRectangle(fade, null, new Rect(0, horizon - 2, g.W, depth * 0.35));
    }

    /// <summary>White flash that decays after a cut.</summary>
    public static void Flash(Gfx g, double at, double strength = 0.85)
    {
        var dt = g.T - at;
        if (dt < 0 || dt > 0.5) return;
        g.Dc.DrawRectangle(Gfx.Solid(Palette.A(Colors.White, strength * Math.Exp(-dt * 9))), null, new Rect(0, 0, g.W, g.H));
    }

    /// <summary>A word that hits the screen: oversized, then lands with a small shake.</summary>
    public static void Slam(Gfx g, string text, double x, double y, double size, Brush brush, double at, Color? glow = null, double tracking = 0, Typeface? face = null)
    {
        var dt = g.T - at;
        if (dt < 0) return;
        var p = Ease.Span(g.T, at, 0.22);
        var scale = Ease.Lerp(1.9, 1, Ease.OutCubic(p));
        var shake = Math.Sin(g.T * 95) * g.U * 1.2 * (1 - p);
        using (g.At(x + shake, y, scale, 0, Ease.Span(g.T, at, 0.07)))
        {
            if (glow is { } c) g.GlowText(text, 0, 0, size, c, face, tracking, 1 + 2 * (1 - p));
            g.Text(text, 0, 0, size, brush, face, tracking);
        }
    }

    /// <summary>Gradient text with a light band sweeping across it.</summary>
    public static void Shine(Gfx g, string text, double x, double y, double size, Brush fill, double sweepAt, double tracking = 0)
    {
        var geometry = Gfx.TextGeometry(text, size, Gfx.Display, tracking);
        using (g.At(x, y))
        {
            g.Dc.DrawGeometry(fill, null, geometry);
            var p = Ease.Span(g.T, sweepAt, 0.7);
            if (p is > 0 and < 1)
            {
                var bounds = geometry.Bounds;
                var bandX = bounds.Left - bounds.Width * 0.3 + (bounds.Width * 1.6) * Ease.InOutCubic(p);
                g.Dc.PushClip(geometry);
                var band = new LinearGradientBrush(new GradientStopCollection
                {
                    new(Palette.A(Colors.White, 0), 0), new(Palette.A(Colors.White, 0.75), 0.5), new(Palette.A(Colors.White, 0), 1),
                }, 0);
                band.Freeze();
                g.Dc.PushTransform(new SkewTransform(-20, 0));
                g.Dc.DrawRectangle(band, null, new Rect(bandX, bounds.Top - size, size * 0.6, bounds.Height + size * 2));
                g.Dc.Pop();
                g.Dc.Pop();
            }
        }
    }

    /// <summary>Text typed in over a span, for chat bubbles.</summary>
    public static string Typed(string text, double t, double start, double length) =>
        text[..(int)Math.Round(text.Length * Ease.Span(t, start, length))];

    /// <summary>Chat bubble; mine sits right in accent, the AI's left on a card.</summary>
    public static double Bubble(Gfx g, string text, double x, double y, double maxWidth, double size, bool mine, double appear, string? author = null)
    {
        var p = Ease.OutBack(Ease.Span(g.T, appear, 0.35), 1.2);
        if (g.T < appear) return 0;
        var lines = Gfx.Wrap(text.Length == 0 ? " " : text, size, Gfx.Body, maxWidth - size * 2.2);
        var lineHeight = size * 1.35;
        var head = author is null ? 0 : size * 1.5;
        var width = Math.Min(maxWidth, lines.Max(l => Gfx.Measure(l, size, Gfx.Body)) + size * 2.2);
        var height = lines.Count * lineHeight + size * 1.4 + head;
        var left = mine ? x - width : x;
        using (g.At(left + width / 2, y + height / 2, Ease.Lerp(0.85, 1, p), 0, Ease.Clamp(p)))
        {
            var rect = new Rect(-width / 2, -height / 2, width, height);
            g.Box(rect, size * 0.9, mine ? Gfx.Solid(Palette.A(Palette.Accent, 0.22)) : Gfx.Solid(Palette.Panel),
                mine ? Gfx.Solid(Palette.A(Palette.Accent, 0.5)) : Gfx.Solid(Palette.Line), 2);
            var top = -height / 2 + size * 0.7;
            if (author is not null)
            {
                g.Logo(-width / 2 + size * 1.5, top + size * 0.45, size * 1.05);
                g.TextLeft(author, -width / 2 + size * 2.4, top + size * 0.45, size * 0.72, Gfx.Solid(Palette.Text), Gfx.Condensed, 0.06);
                top += head;
            }
            for (var i = 0; i < lines.Count; i++)
                g.TextLeft(lines[i], -width / 2 + size * 1.1, top + lineHeight * (i + 0.5), size, Gfx.Solid(Palette.Text), Gfx.Body);
        }
        return height;
    }

    /// <summary>Settings card with switches flipping on one after another.</summary>
    public static void Toggles(Gfx g, Rect card, string title, (string Label, double At)[] rows, double appear)
    {
        var p = Ease.OutCubic(Ease.Span(g.T, appear, 0.45));
        if (g.T < appear) return;
        var u = card.Width / 100;
        using (g.At(card.X + card.Width / 2, card.Y + card.Height / 2 + (1 - p) * u * 25, 1, 0, p))
        {
            var rect = new Rect(-card.Width / 2, -card.Height / 2, card.Width, card.Height);
            g.Box(rect, u * 5, Gfx.Solid(Palette.A(Palette.Panel, 0.96)), Gfx.Solid(Palette.Line), 2);
            g.TextLeft(title.ToUpperInvariant(), rect.Left + u * 6, rect.Top + u * 9, u * 4.2, Gfx.Solid(Palette.Muted), Gfx.Condensed, 0.08);
            var rowHeight = (card.Height - u * 18) / rows.Length;
            for (var i = 0; i < rows.Length; i++)
            {
                var (label, at) = rows[i];
                var y = rect.Top + u * 16 + rowHeight * (i + 0.5);
                var on = Ease.OutBack(Ease.Span(g.T, at, 0.28), 2.2);
                var done = Ease.Span(g.T, at + 0.15, 0.2);
                if (i > 0) g.Dc.DrawLine(new Pen(Gfx.Solid(Palette.Line), 1.5), new Point(rect.Left + u * 6, y - rowHeight / 2), new Point(rect.Right - u * 6, y - rowHeight / 2));
                g.TextLeft(label, rect.Left + u * 6, y, u * 5, Gfx.Solid(Palette.Text), Gfx.BodyBold);
                if (done > 0)
                {
                    using (g.At(rect.Right - u * 26, y, Ease.OutBack(done, 2), 0, done))
                        g.Icon("\uE73E", 0, 0, u * 4.5, Gfx.Solid(Palette.Good));
                }
                g.Switch(rect.Right - u * 13, y, u * 6.5, Math.Clamp(on, 0, 1.08));
            }
        }
    }
}
