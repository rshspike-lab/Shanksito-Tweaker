using System.Windows;
using System.Windows.Media;

namespace ShanksitoPromo;

/// <summary>Landscape 16:9 ad, about 46 s: same story, more room to show the real app.</summary>
public sealed class YouTubeAd(Assets assets) : IAd
{
    private readonly Particles _particles = new(110, 23);

    public string Name => "shanksito-youtube";
    public int Width => 1920;
    public int Height => 1080;
    public double Beats => 98;

    private static double B(double beats) => Scene.B(beats);

    private static readonly string[] Clutter =
        ["Mises à jour", "Launchers", "Télémétrie", "Overlays", "Navigateur", "Sync cloud", "Applis au démarrage", "Tâches planifiées", "Services inutiles", "Enregistrement Xbox"];

    private static readonly (string Key, string Tag, Color Color)[] GameList =
    [
        ("valorant", "Windows + guide", Palette.Accent),
        ("fortnite", "Réglé en 1 clic", Palette.Info),
        ("minecraft", "Réglé en 1 clic", Palette.Good),
        ("roblox", "Réglé en 1 clic", Palette.Accent2),
        ("lol", "Windows + guide", Palette.Warn),
        ("cs2", "Windows + guide", Palette.Violet),
        ("rocketleague", "Windows + guide", Palette.Info),
        ("apex", "Windows + guide", Palette.Accent),
    ];

    public IReadOnlyList<Part> Music
    {
        get
        {
            var full = new Part(Kick: true, Clap: true, Hats: true, Bass: true, Pad: true, Arp: true);
            var lift = full with { OpenHats = true };
            var bars = new List<Part>
            {
                new(Pad: true, Arp: true, Filter: 0.3, Level: 0.8),
                new(Kick: true, Pad: true, Arp: true, Hats: true, Roll: true, Filter: 0.45),
            };
            for (var i = 2; i < 10; i++) bars.Add(full);
            for (var i = 10; i < 17; i++) bars.Add(lift);
            bars.Add(new Part(Pad: true, Arp: true, Filter: 0.5));
            bars.Add(new Part(Pad: true, Arp: true, Hats: true, Filter: 0.6));
            bars.Add(new Part(Kick: true, Pad: true, Hats: true, Roll: true, Filter: 0.65));
            for (var i = 20; i < 24; i++) bars.Add(lift);
            bars.Add(new Part(Pad: true, Filter: 0.45));
            return bars;
        }
    }

    public IEnumerable<SoundCue> Sounds
    {
        get
        {
            foreach (var b in new[] { 0.5, 2.5, 4.5 }) yield return new(B(b), Cue.Slam, 0.55);
            yield return new(B(4), Cue.Riser, 0.85, B(4));
            yield return new(B(8), Cue.Impact);
            yield return new(B(14), Cue.Whoosh, 0.6, 0.6);
            for (var i = 0; i < Clutter.Length; i++) yield return new(B(15 + i * 0.45), Cue.Click, 0.4);
            yield return new(B(20), Cue.Slam, 0.8);
            yield return new(B(20.6), Cue.Whoosh, 0.8, 0.8);
            yield return new(B(24), Cue.Whoosh, 0.7, 0.7);
            foreach (var b in new[] { 27.0, 30, 33 }) yield return new(B(b), Cue.Click, 0.7);
            yield return new(B(40), Cue.Slam, 0.7);
            for (var i = 0; i < GameList.Length; i++) yield return new(B(41 + i * 0.5), Cue.Click, 0.6);
            yield return new(B(48), Cue.Whoosh, 0.7, 0.7);
            yield return new(B(56), Cue.Whoosh, 0.7, 0.7);
            foreach (var b in new[] { 59.0, 60, 61, 62 }) yield return new(B(b), Cue.Click, 0.9);
            yield return new(B(62.3), Cue.Ding, 0.7);
            yield return new(B(68), Cue.Whoosh, 0.5, 0.6);
            for (var t = B(68.6); t < B(70.4); t += 0.085) yield return new(t, Cue.Type, 0.5);
            for (var t = B(71.6); t < B(74.4); t += 0.07) yield return new(t, Cue.Type, 0.4);
            yield return new(B(76), Cue.Riser, 0.9, B(4));
            yield return new(B(80), Cue.Impact);
            foreach (var b in new[] { 80.5, 82, 83.5 }) yield return new(B(b), Cue.Slam, 0.5);
            yield return new(B(85), Cue.Ding, 0.6);
            yield return new(B(88), Cue.Whoosh, 0.6, 0.6);
            yield return new(B(90.5), Cue.Click, 1);
            yield return new(B(96), Cue.Down, 0.8, B(2));
        }
    }

    public void Draw(Gfx g)
    {
        var beat = g.T / Synth.Beat;
        var energy = beat < 8 ? 0.6 : beat is >= 68 and < 76 ? 0.55 : 1;
        Scene.Backdrop(g, _particles, energy);
        if (beat < 8) Hook(g);
        else if (beat < 14) Logo(g);
        else if (beat < 24) Problem(g);
        else if (beat < 40) Dashboard(g);
        else if (beat < 56) Games(g);
        else if (beat < 68) OneClick(g);
        else if (beat < 76) Ai(g);
        else if (beat < 88) Trust(g);
        else End(g);
        Scene.Flash(g, B(8));
        Scene.Flash(g, B(80));
        foreach (var cut in new[] { 24.0, 40, 56 }) Scene.Flash(g, B(cut), 0.2);
    }

    // 0-8.
    private static void Hook(Gfx g)
    {
        var lines = new[] { ("Plus de FPS.", 0.5, Palette.Text), ("Moins de latence.", 2.5, Palette.Text), ("Tout est annulable.", 4.5, Palette.Good) };
        for (var i = 0; i < lines.Length; i++)
        {
            var (text, at, color) = lines[i];
            var p = Ease.OutQuint(Ease.Span(g.T, B(at), 0.5));
            if (p <= 0) continue;
            var y = g.H * (0.33 + i * 0.17);
            g.Box(new Rect(150, y - 55, 10, 110 * p), 5, i == 2 ? Gfx.Solid(Palette.Good) : Gfx.Brand);
            using (g.Clip(new Rect(180, y - 90, g.W, 180)))
            using (g.At((1 - p) * -500, 0))
                g.TextLeft(text, 200, y, 116, i == 2 ? Gfx.Gradient(Palette.Good, Palette.Info) : Gfx.Solid(color));
        }
        // A ring builds on the right, waiting for the drop.
        var ring = Ease.InOutCubic(Ease.Span(g.T, B(1), B(7)));
        g.Glow(g.W * 0.77, g.H * 0.5, 420, Palette.Accent, 0.22 * ring);
        g.Dc.DrawEllipse(null, new Pen(Gfx.Solid(Palette.A(Palette.Raised, 0.9)), 36), new Point(g.W * 0.77, g.H * 0.5), 260, 260);
        g.Ring(g.W * 0.77, g.H * 0.5, 260, 36, ring * 0.92, Gfx.BrandDiagonal);
        g.Text($"{(int)(ring * 92)}", g.W * 0.77, g.H * 0.5 - 10, 170, Gfx.Solid(Palette.Text));
    }

    // 8-14.
    private static void Logo(Gfx g)
    {
        var cx = g.W / 2;
        var cy = g.H * 0.40;
        for (var k = 0; k < 3; k++)
        {
            var p = Ease.Span(g.T, B(8.2) + k * 0.12, 1.0);
            if (p is > 0 and < 1)
                g.Dc.DrawEllipse(null, new Pen(Gfx.Solid(Palette.A(k == 1 ? Palette.Accent2 : Palette.Accent, 0.55 * (1 - p))), 10 * (1 - p) + 2), new Point(cx, cy), g.W * 0.5 * Ease.OutCubic(p), g.W * 0.5 * Ease.OutCubic(p));
        }
        var exit = Ease.InCubic(Ease.Span(g.T, B(13.4), B(0.6)));
        using (g.At(0, 0, 1, 0, 1 - exit))
        {
            var pop = Ease.OutBack(Ease.Span(g.T, B(8.3), 0.45), 2.2);
            g.Glow(cx, cy, 330, Palette.Accent, 0.35 * Ease.Clamp(pop));
            g.Logo(cx, cy + Math.Sin(g.T * 2.2) * 6, 220 * pop);
            var name = Ease.OutBack(Ease.Span(g.T, B(9), 0.5), 1.4);
            using (g.At(cx, g.H * 0.64 + (1 - Ease.Clamp(name)) * 60, 1, 0, Ease.Clamp(name)))
                g.Text("SHANKSITO TWEAKER", 0, 0, 120, Gfx.Solid(Palette.Text), Gfx.Display, 0.04);
            var tag = Ease.OutCubic(Ease.Span(g.T, B(10.5), 0.5));
            using (g.At(cx, g.H * 0.75, 1, 0, tag))
                g.Text("L'optimiseur PC des gamers · gratuit · IA locale", 0, 0, 40, Gfx.Solid(Palette.Muted), Gfx.Body);
        }
    }

    // 14-24: background clutter, then swept away.
    private static void Problem(Gfx g)
    {
        var title = Ease.OutCubic(Ease.Span(g.T, B(14.2), 0.5));
        using (g.At(0, (1 - title) * 30, 1, 0, title))
        {
            g.TextLeft("Pendant que tu joues,", 150, g.H * 0.40, 72, Gfx.Solid(Palette.Text));
            g.TextLeft("ton PC fait mille trucs.", 150, g.H * 0.50, 72, Gfx.Brand);
        }
        var sweep = Ease.InCubic(Ease.Span(g.T, B(20.6), B(1.6)));
        var rng = new Random(5);
        for (var i = 0; i < Clutter.Length; i++)
        {
            var at = B(15 + i * 0.45);
            var p = Ease.OutBack(Ease.Span(g.T, at, 0.4), 1.6);
            if (p <= 0) continue;
            var width = Gfx.Measure(Clutter[i], 34, Gfx.BodyBold) + 110;
            // Kept fully on screen, between the title and the right edge.
            var x = g.W * 0.60 + width / 2 + rng.NextDouble() * (g.W * 0.37 - width);
            var y = g.H * (0.16 + i * 0.075);
            var drift = Math.Sin(g.T * 1.3 + i) * 12;
            var away = sweep * (g.W * 0.6 + i * 40);
            using (g.At(x + away, y + drift, Ease.Clamp(p) * (1 - sweep * 0.4), (1 - Ease.Clamp(p)) * 12 + sweep * 25, Ease.Clamp(p) * (1 - sweep)))
            {
                var pill = Gfx.Centered(0, 0, width, 70);
                g.Box(pill, 35, Gfx.Solid(Palette.A(Palette.Panel, 0.95)), Gfx.Solid(Palette.A(Palette.Warn, 0.4)), 2);
                g.Dc.DrawEllipse(Gfx.Solid(Palette.Warn), null, new Point(pill.Left + 36, 0), 8, 8);
                g.TextLeft(Clutter[i], pill.Left + 60, 0, 34, Gfx.Solid(Palette.Text), Gfx.BodyBold);
            }
        }
        if (g.T >= B(20))
        {
            Scene.Slam(g, "Shanksito fait le tri.", g.W * 0.31, g.H * 0.68, 64, Gfx.Gradient(Palette.Good, Palette.Info), B(20), Palette.Good);
            var w = 760 * Ease.OutExpo(Ease.Span(g.T, B(20.4), 0.5));
            g.Box(new Rect(150, g.H * 0.74, w, 8), 4, Gfx.Gradient(Palette.Good, Palette.Info));
        }
    }

    /// <summary>A laptop with the app on its screen. Returns the screen rectangle.</summary>
    private static Rect Laptop(Gfx g, double cx, double cy, double width)
    {
        var screenH = width / 1.77;
        var lid = Gfx.Centered(cx, cy, width + 40, screenH + 40);
        g.Glow(cx, cy, width * 0.75, Palette.Accent, 0.16);
        g.Box(lid, 26, Gfx.Solid(Palette.Hex("#0C0F15")), Gfx.Solid(Palette.Line), 3);
        var screen = Gfx.Centered(cx, cy, width, screenH);
        var baseTop = lid.Bottom + 4;
        var deck = new StreamGeometry();
        using (var c = deck.Open())
        {
            c.BeginFigure(new Point(lid.Left - 40, baseTop), true, true);
            c.LineTo(new Point(lid.Right + 40, baseTop), true, false);
            c.LineTo(new Point(lid.Right + 90, baseTop + 26), true, false);
            c.LineTo(new Point(lid.Left - 90, baseTop + 26), true, false);
        }
        deck.Freeze();
        g.Dc.DrawGeometry(Gfx.Gradient(Palette.Hex("#1B2130"), Palette.Hex("#0D1017"), 90), new Pen(Gfx.Solid(Palette.Line), 2), deck);
        return screen;
    }

    private static void Callout(Gfx g, string text, Point target, Point label, double at, Color color)
    {
        var p = Ease.OutCubic(Ease.Span(g.T, at, 0.5));
        if (p <= 0) return;
        var mid = new Point(Ease.Lerp(target.X, label.X, p), Ease.Lerp(target.Y, label.Y, p));
        g.Dc.DrawLine(new Pen(Gfx.Solid(Palette.A(color, 0.9)), 3), target, mid);
        g.Dc.DrawEllipse(Gfx.Solid(color), new Pen(Gfx.Solid(Palette.A(color, 0.35)), 10), target, 9, 9);
        var width = Gfx.Measure(text, 34, Gfx.BodyBold) + 56;
        using (g.At(label.X, label.Y, Ease.Lerp(0.8, 1, Ease.OutBack(p)), 0, p))
        {
            var pill = Gfx.Centered(0, 0, width, 70);
            g.Box(pill, 35, Gfx.Solid(Palette.A(Palette.Panel, 0.97)), Gfx.Solid(color), 3);
            g.Text(text, 0, 0, 34, Gfx.Solid(Palette.Text), Gfx.BodyBold);
        }
    }

    // 24-40: the real dashboard, annotated.
    private void Dashboard(Gfx g)
    {
        var rise = Ease.OutCubic(Ease.Span(g.T, B(24), 0.8));
        var push = Ease.InOutCubic(Ease.Span(g.T, B(24.5), B(15)));
        var width = Ease.Lerp(1100, 1200, push);
        var cx = g.W * 0.645;
        var cy = g.H * 0.47 + (1 - rise) * g.H;
        var screen = Laptop(g, cx, cy, width);
        var shot = assets.Get("home", 1500, new Int32Rect(0, 0, 2480, 1400));
        g.Image(shot, screen, 8);

        var title = Ease.OutCubic(Ease.Span(g.T, B(25), 0.5));
        using (g.At(0, (1 - title) * 30, 1, 0, title))
        {
            g.TextLeft("UN DIAGNOSTIC", 80, g.H * 0.08, 46, Gfx.Solid(Palette.Muted), Gfx.Condensed, 0.2);
            g.TextLeft("complet de ton PC", 80, g.H * 0.145, 56, Gfx.Solid(Palette.Text));
        }
        Point At(double x, double y) => new(screen.X + screen.Width * x, screen.Y + screen.Height * y);
        Callout(g, "Score de configuration", At(0.31, 0.45), new Point(260, g.H * 0.40), B(27), Palette.Accent2);
        Callout(g, "Ce qui bride tes FPS", At(0.83, 0.37), new Point(g.W - 300, g.H * 0.11), B(30), Palette.Accent);
        Callout(g, "Ta config détectée", At(0.46, 0.243), new Point(300, g.H * 0.26), B(33), Palette.Info);
    }

    // 40-56: eight cards flip in, then the real library.
    private void Games(Gfx g)
    {
        Scene.Slam(g, "8 jeux pris en charge", g.W / 2, g.H * 0.12, 86, Gfx.Brand, B(40), Palette.Accent);
        var swap = Ease.InOutCubic(Ease.Span(g.T, B(48), B(1.2)));
        if (swap < 1)
        {
            using (g.Opacity(1 - swap))
            {
                for (var i = 0; i < GameList.Length; i++)
                {
                    var (key, tag, color) = GameList[i];
                    var flip = Ease.OutBack(Ease.Span(g.T, B(41 + i * 0.5), 0.45), 1.5);
                    if (flip <= 0) continue;
                    var col = i % 4;
                    var row = i / 4;
                    var cx = g.W * (0.14 + col * 0.24);
                    var cy = g.H * (0.40 + row * 0.33);
                    var m = Matrix.Identity;
                    m.Scale(Math.Max(0.02, flip), 1);
                    m.Translate(cx, cy - (1 - Ease.Clamp(flip)) * 40);
                    g.Dc.PushTransform(new MatrixTransform(m));
                    var card = Gfx.Centered(0, 0, 400, 270);
                    g.Box(card, 30, Gfx.Solid(Palette.A(Palette.Panel, 0.96)), Gfx.Solid(Palette.A(color, 0.5)), 3);
                    g.Glow(0, -20, 200, color, 0.2);
                    g.Picture(assets.Logo(key, 320, 130), 0, -22);
                    var good = tag.StartsWith("Réglé");
                    var tw = Gfx.Measure(tag, 26, Gfx.BodyBold) + 36;
                    g.Box(Gfx.Centered(0, 90, tw, 46), 23, Gfx.Solid(Palette.A(good ? Palette.Good : Palette.Muted, 0.18)));
                    g.Text(tag, 0, 90, 26, Gfx.Solid(good ? Palette.Good : Palette.Muted), Gfx.BodyBold);
                    g.Dc.Pop();
                }
            }
        }
        if (swap > 0)
        {
            var frame = Gfx.Centered(g.W / 2, 0, 980 + 60 * Ease.Span(g.T, B(48), B(8)), 0);
            frame.Height = frame.Width / 1.442;
            frame.Y = g.H * 0.585 - frame.Height / 2;
            using (g.At(0, (1 - swap) * 80, 1, 0, swap))
            {
                g.Glow(frame.X + frame.Width / 2, frame.Y + frame.Height / 2, 760, Palette.Accent, 0.15);
                g.Box(new Rect(frame.X - 10, frame.Y - 10, frame.Width + 20, frame.Height + 20), 26, Gfx.Solid(Palette.Raised), Gfx.Solid(Palette.Line), 3);
                g.Image(assets.Get("games", 1400), frame, 18);
            }
        }
    }

    // 56-68: Minecraft, fixed in one click.
    private void OneClick(Gfx g)
    {
        var rise = Ease.OutCubic(Ease.Span(g.T, B(56), 0.7));
        var frame = new Rect(70, g.H * 0.17 + (1 - rise) * g.H, 1000, 1000 / 1.442);
        g.Glow(frame.X + frame.Width / 2, frame.Y + frame.Height / 2, 640, Palette.Good, 0.12);
        g.Box(new Rect(frame.X - 10, frame.Y - 10, frame.Width + 20, frame.Height + 20), 26, Gfx.Solid(Palette.Raised), Gfx.Solid(Palette.Line), 3);
        var shot = assets.Get("game_minecraft", 1300);
        var zoom = Ease.Lerp(1, 1.12, Ease.InOutCubic(Ease.Span(g.T, B(57), B(10))));
        using (g.Clip(frame, 18))
        {
            var w = frame.Width * zoom;
            var h = w / 1.442;
            g.Dc.DrawImage(shot, new Rect(frame.X + frame.Width / 2 - w * 0.55, frame.Y + frame.Height / 2 - h * 0.5, w, h));
        }
        var head = Ease.OutCubic(Ease.Span(g.T, B(57), 0.5));
        using (g.At(0, (1 - head) * 30, 1, 0, head))
        {
            g.TextLeft("RÉGLÉ EN 1 CLIC", 1140, g.H * 0.13, 70, Gfx.Brand);
            g.TextLeft("Jeu fermé, chaque valeur sauvegardée", 1140, g.H * 0.215, 34, Gfx.Solid(Palette.Muted), Gfx.Body);
        }
        Scene.Toggles(g, new Rect(1130, g.H * 0.30, 700, 520), "Minecraft",
            [("Distance d'affichage 12", B(59)), ("Particules allégées", B(60)), ("Chunks en arrière-plan", B(61)), ("GPU dédié pour Java", B(62))], B(58));
        var note = Ease.OutCubic(Ease.Span(g.T, B(64), 0.5));
        using (g.At(0, 0, 1, 0, note))
        {
            g.Icon("\uE7A7", 1160, g.H * 0.88, 40, Gfx.Solid(Palette.Good));
            g.TextLeft("Un clic pour revenir en arrière", 1205, g.H * 0.88, 36, Gfx.Solid(Palette.Good), Gfx.BodyBold);
        }
    }

    // 68-76: the local AI.
    private static void Ai(Gfx g)
    {
        var head = Ease.OutCubic(Ease.Span(g.T, B(68), 0.5));
        using (g.At(g.W / 2, g.H * 0.11, 1, 0, head))
        {
            var chip = Gfx.Centered(0, 0, 480, 84);
            g.Box(chip, 42, Gfx.Solid(Palette.A(Palette.Violet, 0.18)), Gfx.Solid(Palette.A(Palette.Violet, 0.5)), 3);
            g.Text("IA LOCALE", 0, 0, 46, Gfx.Solid(Palette.Violet), Gfx.Display, 0.2);
            g.Text("Elle tourne sur ton PC : rien ne part sur internet", 0, 80, 34, Gfx.Solid(Palette.Muted), Gfx.Body);
        }
        const string question = "Pourquoi j'ai des chutes de FPS sur Minecraft ?";
        Scene.Bubble(g, Scene.Typed(question, g.T, B(68.6), B(1.8)), g.W * 0.80, g.H * 0.30, 900, 38, true, B(68.5));
        if (g.T >= B(70.8) && g.T < B(71.6))
        {
            var box = new Rect(g.W * 0.20, g.H * 0.46, 190, 96);
            g.Box(box, 34, Gfx.Solid(Palette.Panel), Gfx.Solid(Palette.Line), 2);
            for (var k = 0; k < 3; k++)
            {
                var bounce = Math.Max(0, Math.Sin(g.T * 12 - k * 0.9)) * 12;
                g.Dc.DrawEllipse(Gfx.Solid(Palette.Muted), null, new Point(box.X + 55 + k * 40, box.Y + 48 - bounce), 10, 10);
            }
        }
        const string reply = "Ta distance d'affichage est à 32 chunks, le maximum. Passe-la à 12 : c'est le plus gros gain du jeu. Je te propose le réglage, c'est toi qui confirmes.";
        Scene.Bubble(g, Scene.Typed(reply, g.T, B(71.6), B(2.8)), g.W * 0.20, g.H * 0.46, 1100, 38, false, B(71.6), "SHANKSITO AI");
    }

    // 76-88: the promises, then free.
    private static void Trust(Gfx g)
    {
        if (g.T < B(80))
        {
            var p = Ease.OutCubic(Ease.Span(g.T, B(76.5), 0.6));
            using (g.At(g.W / 2, g.H * 0.46, Ease.Lerp(0.9, 1.05, Ease.Span(g.T, B(76.5), B(3.5))), 0, p))
                g.Text("Et surtout…", 0, 0, 110, Gfx.Solid(Palette.Text));
            return;
        }
        var pills = new[]
        {
            ("\uE74E", "Sauvegardé avant chaque changement", 80.5, Palette.Good),
            ("\uE7A7", "Annulable en un clic", 82.0, Palette.Info),
            ("\uE943", "Code ouvert sur GitHub", 83.5, Palette.Violet),
        };
        for (var i = 0; i < pills.Length; i++)
        {
            var (glyph, text, at, color) = pills[i];
            var p = Ease.OutBack(Ease.Span(g.T, B(at), 0.45), 1.6);
            if (p <= 0) continue;
            var y = g.H * (0.22 + i * 0.16);
            using (g.At(g.W / 2, y, Ease.Lerp(0.7, 1, Ease.Clamp(p)), 0, Ease.Clamp(p)))
            {
                var card = Gfx.Centered(0, 0, 1060, 120);
                g.Box(card, 60, Gfx.Solid(Palette.A(Palette.Panel, 0.96)), Gfx.Solid(Palette.A(color, 0.55)), 3);
                g.Dc.DrawEllipse(Gfx.Solid(Palette.A(color, 0.2)), null, new Point(card.Left + 70, 0), 40, 40);
                g.Icon(glyph, card.Left + 70, 0, 38, Gfx.Solid(color));
                g.TextLeft(text, card.Left + 130, 0, 46, Gfx.Solid(Palette.Text), Gfx.BodyBold);
            }
        }
        var free = Ease.Span(g.T, B(85), 0.22);
        if (free > 0)
        {
            using (g.At(g.W / 2, g.H * 0.80, Ease.Lerp(1.6, 1, Ease.OutCubic(free)), 0, Ease.Clamp(free * 3)))
            {
                g.GlowText("100 % GRATUIT", 0, 0, 110, Palette.Accent);
                Scene.Shine(g, "100 % GRATUIT", 0, 0, 110, Gfx.Brand, B(86));
            }
            var sub = Ease.OutCubic(Ease.Span(g.T, B(85.6), 0.5));
            using (g.At(g.W / 2, g.H * 0.89, 1, 0, sub))
                g.Text("Sans compte · sans pub · Windows 10 et 11", 0, 0, 38, Gfx.Solid(Palette.Muted), Gfx.Body);
        }
    }

    // 88-98: call to action.
    private void End(Gfx g)
    {
        var pop = Ease.OutBack(Ease.Span(g.T, B(88), 0.5), 2);
        var cx = g.W / 2;
        g.Glow(cx, g.H * 0.17, 280, Palette.Accent, 0.3 * Ease.Clamp(pop));
        g.Logo(cx, g.H * 0.17 + Math.Sin(g.T * 2) * 5, 150 * pop);
        var name = Ease.OutCubic(Ease.Span(g.T, B(88.4), 0.5));
        using (g.At(cx, g.H * 0.335, 1, 0, name))
            g.Text("SHANKSITO TWEAKER", 0, 0, 96, Gfx.Solid(Palette.Text), Gfx.Display, 0.04);

        var button = Ease.OutBack(Ease.Span(g.T, B(89.2), 0.45));
        var press = Ease.Bump(Ease.Span(g.T, B(90.5), 0.25));
        var buttonY = g.H * 0.50;
        using (g.At(cx, buttonY, Ease.Clamp(button) * (1 - 0.06 * press), 0, Ease.Clamp(button)))
        {
            var pill = Gfx.Centered(0, 0, 620, 120);
            g.Glow(0, 0, 360, Palette.Accent, 0.25 + 0.3 * press);
            g.Box(pill, 60, Gfx.Brand);
            g.Box(pill, 60, null, Gfx.Gradient(Palette.A(Colors.White, 0.4), Palette.A(Colors.White, 0), 90), 3);
            g.Icon("\uE896", -225, 0, 46, Brushes.White);
            g.Text("TÉLÉCHARGER", 35, 0, 52, Brushes.White, Gfx.Display, 0.05);
        }
        // A cursor glides to the button and clicks.
        var move = Ease.InOutCubic(Ease.Span(g.T, B(89.4), B(1.1)));
        if (move > 0)
        {
            var px = Ease.Lerp(g.W * 0.80, cx + 150, move);
            var py = Ease.Lerp(g.H * 0.92, buttonY + 20, move);
            using (g.At(px, py, 1 - 0.12 * press))
            {
                var arrow = Geometry.Parse("M0,0 L0,46 L12,35 L21,55 L30,51 L21,31 L37,31 Z");
                g.Dc.DrawGeometry(Brushes.White, new Pen(Gfx.Solid(Palette.Bg), 3), arrow);
            }
            var ripple = Ease.Span(g.T, B(90.5), 0.6);
            if (ripple is > 0 and < 1)
                g.Dc.DrawEllipse(null, new Pen(Gfx.Solid(Palette.A(Colors.White, 0.6 * (1 - ripple))), 4), new Point(cx + 150, buttonY + 20), 30 + 90 * ripple, 30 + 90 * ripple);
        }
        var url = Ease.OutCubic(Ease.Span(g.T, B(91.5), 0.5));
        using (g.At(cx, g.H * 0.645, 1, 0, url))
        {
            g.Text("github.com/rshspike-lab/Shanksito-Tweaker", 0, 0, 40, Gfx.Solid(Palette.Text), Gfx.Body);
            g.Text("LIEN EN DESCRIPTION", 0, 62, 34, Gfx.Solid(Palette.Muted), Gfx.Condensed, 0.3);
        }
        // The eight supported games, as a row of their logos.
        for (var i = 0; i < GameList.Length; i++)
        {
            var p = Ease.OutBack(Ease.Span(g.T, B(92.2) + i * 0.06, 0.4), 1.8);
            if (p <= 0) continue;
            var x = g.W * (0.095 + i * 0.116);
            using (g.At(x, g.H * 0.87, Ease.Clamp(p), 0, Ease.Clamp(p)))
                g.Picture(assets.Logo(GameList[i].Key, 190, 78), 0, 0);
        }
    }
}
