using System.Windows;
using System.Windows.Media;

namespace ShanksitoPromo;

/// <summary>Vertical 9:16 ad, about 25 s, every cut on the beat.</summary>
public sealed class TikTokAd(Assets assets) : IAd
{
    private readonly Particles _particles = new(80, 11);

    public string Name => "shanksito-tiktok";
    public int Width => 1080;
    public int Height => 1920;
    public double Beats => 53;

    private static double B(double beats) => Scene.B(beats);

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
            var full = new Part(Kick: true, Clap: true, Hats: true, OpenHats: true, Bass: true, Pad: true, Arp: true);
            var bars = new List<Part>
            {
                new(Kick: true, Pad: true, Filter: 0.25, Level: 0.8),
                new(Kick: true, Pad: true, Hats: true, Roll: true, Filter: 0.4, Level: 0.85),
            };
            for (var i = 2; i < 10; i++) bars.Add(full);
            bars.Add(new Part(Pad: true, Arp: true, Filter: 0.55));
            bars.Add(new Part(Kick: true, Pad: true, Hats: true, Roll: true, Filter: 0.6));
            bars.Add(full);
            bars.Add(new Part(Pad: true, Filter: 0.5));
            return bars;
        }
    }

    public IEnumerable<SoundCue> Sounds
    {
        get
        {
            foreach (var b in new[] { 0.0, 1, 2 }) yield return new(B(b), Cue.Slam, 0.8);
            yield return new(B(4), Cue.Glitch, 0.8, 0.3);
            yield return new(B(6), Cue.Glitch, 0.9, 0.3);
            yield return new(B(7.5), Cue.Glitch, 1, B(0.5));
            yield return new(B(4), Cue.Riser, 0.9, B(4));
            yield return new(B(8), Cue.Impact);
            yield return new(B(9.5), Cue.Whoosh, 0.8, 0.5);
            yield return new(B(9.8), Cue.Slam, 0.7);
            yield return new(B(16), Cue.Slam, 0.8);
            yield return new(B(18), Cue.Slam, 0.8);
            yield return new(B(19.6), Cue.Whoosh, 0.7, 0.5);
            for (var i = 0; i < GameList.Length; i++) yield return new(B(20.5 + i * 0.7), Cue.Click, 0.7);
            yield return new(B(27.4), Cue.Whoosh, 0.7, 0.5);
            yield return new(B(28), Cue.Whoosh, 0.6, 0.6);
            foreach (var b in new[] { 30.5, 31.5, 32.5, 33.5 }) yield return new(B(b), Cue.Click, 0.9);
            yield return new(B(33.8), Cue.Ding, 0.7);
            yield return new(B(35.7), Cue.Whoosh, 0.6, 0.5);
            yield return new(B(39), Cue.Ding, 0.9);
            for (var t = B(40.2); t < B(41.6); t += 0.085) yield return new(t, Cue.Type, 0.55);
            for (var t = B(42.4); t < B(43.7); t += 0.07) yield return new(t, Cue.Type, 0.45);
            yield return new(B(44), Cue.Riser, 0.9, B(4));
            yield return new(B(44.5), Cue.Slam, 0.7);
            yield return new(B(45.5), Cue.Slam, 0.8);
            yield return new(B(48), Cue.Impact);
            yield return new(B(49.5), Cue.Ding, 0.6);
        }
    }

    public void Draw(Gfx g)
    {
        var beat = g.T / Synth.Beat;
        var energy = beat < 8 ? 0.55 : beat is >= 40 and < 44 ? 0.5 : 1;
        Scene.Backdrop(g, _particles, energy);
        if (beat < 8) Hook(g, beat);
        else if (beat < 9.5) Stop(g);
        else if (beat < 16) LogoReveal(g);
        else if (beat < 20) OneClick(g);
        else if (beat < 28) Games(g);
        else if (beat < 36) Showcase(g);
        else if (beat < 40) Score(g);
        else if (beat < 44) Ai(g);
        else if (beat < 48) Safe(g);
        else End(g);
        Scene.Flash(g, B(8));
        Scene.Flash(g, B(48));
        Scene.Flash(g, B(16), 0.3);
        Scene.Flash(g, B(36), 0.25);
    }

    // 0-8: three words hit, then the frame rate collapses.
    private void Hook(Gfx g, double beat)
    {
        if (beat >= 7.5)
        {
            // Glitch out: the frame cut in shifted slices.
            var slices = 14;
            var rng = new Random((int)(g.T * 60));
            for (var k = 0; k < slices; k++)
            {
                var top = g.H * k / slices;
                using (g.Clip(new Rect(0, top, g.W, g.H / slices + 1)))
                using (g.At(rng.NextDouble() * 120 - 60, 0))
                    HookContent(g, beat);
            }
            return;
        }
        HookContent(g, beat);
    }

    private void HookContent(Gfx g, double beat)
    {
        var shake = beat > 6 ? Math.Sin(g.T * 70) * g.U * 0.8 * (beat - 6) : 0;
        using (g.At(shake, 0))
        {
            Scene.Slam(g, "TON PC", g.W / 2, g.H * 0.27, 150, Gfx.Solid(Palette.Text), B(0));
            Scene.Slam(g, "BRIDE", g.W / 2, g.H * 0.38, 240, Gfx.Brand, B(1), Palette.Accent);
            Scene.Slam(g, "TES FPS ?", g.W / 2, g.H * 0.49, 150, Gfx.Solid(Palette.Text), B(2));

            var p = Ease.Span(g.T, B(3), B(4));
            if (p <= 0) return;
            var steps = Math.Floor(Ease.InCubic(p) * 14) / 14;
            var fps = (int)Math.Round(Ease.Lerp(144, 41, steps));
            var color = Palette.Mix(Palette.Text, Palette.Accent, steps);
            var y = g.H * 0.70;
            using (g.At(g.W / 2, y, Ease.Lerp(0.6, 1, Ease.OutBack(Ease.Span(g.T, B(3), 0.3))), 0, Ease.Span(g.T, B(3), 0.1)))
            {
                var box = Gfx.Centered(0, 0, g.W * 0.7, 420);
                g.Box(box, 40, Gfx.Solid(Palette.A(Palette.Panel, 0.9)), Gfx.Solid(Palette.A(Palette.Accent, 0.25 + 0.5 * steps)), 3);
                var split = 4 + 26 * steps * (0.5 + 0.5 * Math.Sin(g.T * 40));
                g.Text(fps.ToString(), -split, -70, 220, Gfx.Solid(Palette.A(Palette.Info, 0.55)));
                g.Text(fps.ToString(), split, -70, 220, Gfx.Solid(Palette.A(Palette.Accent, 0.55)));
                g.Text(fps.ToString(), 0, -70, 220, Gfx.Solid(color));
                g.Text("FPS", 0, 62, 48, Gfx.Solid(Palette.Muted), Gfx.Condensed, 0.4);
                // Frame-time bars spiking as the rate drops.
                for (var k = 0; k < 18; k++)
                {
                    var h = 16 + 70 * Math.Abs(Math.Sin(k * 1.7 + g.T * 6)) * steps;
                    g.Box(new Rect(-g.W * 0.3 + k * g.W * 0.034, 185 - h, g.W * 0.022, h), 4, Gfx.Solid(Palette.A(Palette.Mix(Palette.Good, Palette.Accent, steps), 0.7)));
                }
            }
        }
    }

    // 8-9.5: the drop.
    private static void Stop(Gfx g)
    {
        Scene.Slam(g, "STOP.", g.W / 2, g.H * 0.45, 300, Gfx.Solid(Colors.White), B(8), Palette.Accent);
        var w = g.W * 0.5 * Ease.OutExpo(Ease.Span(g.T, B(8.2), 0.4));
        g.Box(Gfx.Centered(g.W / 2, g.H * 0.55, w, 10), 5, Gfx.Brand);
    }

    // 9.5-16: logo, name, tagline.
    private static void LogoReveal(Gfx g)
    {
        var cy = g.H * 0.38;
        for (var k = 0; k < 3; k++)
        {
            var p = Ease.Span(g.T, B(9.8) + k * 0.12, 0.9);
            if (p is > 0 and < 1)
                g.Dc.DrawEllipse(null, new Pen(Gfx.Solid(Palette.A(k == 1 ? Palette.Accent2 : Palette.Accent, 0.6 * (1 - p))), 10 * (1 - p) + 2), new Point(g.W / 2, cy), g.W * 0.75 * Ease.OutCubic(p), g.W * 0.75 * Ease.OutCubic(p));
        }
        var exit = Ease.InCubic(Ease.Span(g.T, B(15.4), B(0.6)));
        using (g.At(0, -exit * g.H * 0.05, 1, 0, 1 - exit))
        {
            var pop = Ease.OutBack(Ease.Span(g.T, B(9.8), 0.45), 2.2);
            var floaty = Math.Sin(g.T * 2.2) * 8;
            g.Glow(g.W / 2, cy, 380, Palette.Accent, 0.35 * Ease.Clamp(pop));
            g.Logo(g.W / 2, cy + floaty, 290 * pop);

            const string name = "SHANKSITO";
            var size = 132.0;
            var total = Gfx.Measure(name, size, Gfx.Display, 0.04);
            var x = g.W / 2 - total / 2;
            for (var i = 0; i < name.Length; i++)
            {
                var letter = name[i].ToString();
                var w = Gfx.Measure(letter, size, Gfx.Display);
                var p = Ease.OutBack(Ease.Span(g.T, B(10.5) + i * 0.045, 0.35), 1.8);
                using (g.At(x + w / 2, g.H * 0.565 - (1 - Ease.Clamp(p)) * 90, 1, 0, Ease.Clamp(p * 1.4)))
                    g.Text(letter, 0, 0, size, Gfx.Solid(Palette.Text));
                x += w + 0.04 * size;
            }
            var tw = Ease.OutCubic(Ease.Span(g.T, B(11.6), 0.5));
            using (g.At(g.W / 2, g.H * 0.625, 1, 0, tw))
                g.Text("TWEAKER", 0, 0, 62, Gfx.Brand, Gfx.Display, Ease.Lerp(1.2, 0.55, tw));
            var tag = Ease.OutCubic(Ease.Span(g.T, B(12.6), 0.5));
            using (g.At(g.W / 2, g.H * 0.69 + (1 - tag) * 30, 1, 0, tag))
                g.Text("L'optimiseur PC des gamers", 0, 0, 46, Gfx.Solid(Palette.Muted), Gfx.Body);
        }
    }

    // 16-20.
    private static void OneClick(Gfx g)
    {
        Scene.Slam(g, "1 CLIC.", g.W / 2, g.H * 0.40, 230, Gfx.Solid(Palette.Text), B(16), Palette.Info);
        Scene.Slam(g, "8 JEUX.", g.W / 2, g.H * 0.55, 230, Gfx.Brand, B(18), Palette.Accent);
        var cap = Ease.OutCubic(Ease.Span(g.T, B(18.5), 0.4));
        using (g.At(g.W / 2, g.H * 0.66, 1, 0, cap))
            g.Text("Windows réglé pour chacun", 0, 0, 46, Gfx.Solid(Palette.Muted), Gfx.Body);
    }

    // 20-28: the eight games stack up.
    private void Games(Gfx g)
    {
        var head = Ease.OutCubic(Ease.Span(g.T, B(20), 0.4));
        var exit = Ease.InCubic(Ease.Span(g.T, B(27.3), B(0.7)));
        using (g.At(-exit * g.W, 0))
        {
            using (g.At(g.W / 2, g.H * 0.12, 1, 0, head))
            {
                g.Text("TES JEUX", 0, 0, 44, Gfx.Solid(Palette.Muted), Gfx.Condensed, 0.45);
                g.Text("8 PRIS EN CHARGE", 0, 80, 84, Gfx.Brand);
            }
            for (var i = 0; i < GameList.Length; i++)
            {
                var (key, tag, color) = GameList[i];
                var p = Ease.OutCubic(Ease.Span(g.T, B(20.5 + i * 0.7), 0.4));
                if (p <= 0) continue;
                var y = g.H * 0.27 + i * g.H * 0.083;
                var card = Gfx.Centered(g.W / 2 + (1 - p) * g.W, y, g.W * 0.86, g.H * 0.07);
                using (g.Skew(card.X + card.Width / 2, y, -12 * (1 - p)))
                {
                    g.Box(card, 34, Gfx.Solid(Palette.A(Palette.Panel, 0.95)), Gfx.Solid(Palette.A(color, 0.45)), 3);
                    g.Glow(card.Left + 200, y, 170, color, 0.14);
                    var tagWidth = Gfx.Measure(tag, 30, Gfx.BodyBold) + 40;
                    // The real logo, fitted between the left edge and the tag.
                    var logo = assets.Logo(key, card.Width - tagWidth - 130, card.Height - 44);
                    g.Picture(logo, card.Left + 44 + logo.PixelWidth / 2.0, y);
                    g.Box(Gfx.Centered(card.Right - 40 - tagWidth / 2, y, tagWidth, 54), 27, Gfx.Solid(Palette.A(tag.StartsWith("Réglé") ? Palette.Good : Palette.Muted, 0.18)));
                    g.Text(tag, card.Right - 40 - tagWidth / 2, y, 30, Gfx.Solid(tag.StartsWith("Réglé") ? Palette.Good : Palette.Muted), Gfx.BodyBold);
                }
            }
        }
    }

    // 28-36: the real app, then switches flipping.
    private void Showcase(Gfx g)
    {
        var head = Ease.OutCubic(Ease.Span(g.T, B(28.4), 0.4));
        using (g.At(g.W / 2, g.H * 0.11, 1, 0, head))
        {
            g.Text("RÉGLÉ EN", 0, 0, 70, Gfx.Solid(Palette.Text), Gfx.Display, 0.12);
            g.Text("1 CLIC", 0, 100, 150, Gfx.Brand);
        }
        var rise = Ease.OutCubic(Ease.Span(g.T, B(28), 0.6));
        var frame = Gfx.Centered(g.W / 2, g.H * 0.43 + (1 - rise) * g.H * 0.6, g.W * 0.9, g.W * 0.9 / 1.44);
        // The page without the app's sidebar: the content reads better on a phone.
        var shot = assets.Get("game_minecraft", 1300, new Int32Rect(500, 0, 1980, 1720));
        // Full width, a slow vertical pan: nothing is cut on the sides.
        var w = frame.Width;
        var h = w * shot.PixelHeight / shot.PixelWidth;
        var focusX = 0.5;
        var focusY = Ease.Lerp(0.36, 0.56, Ease.InOutCubic(Ease.Span(g.T, B(28.5), B(7))));
        g.Glow(frame.X + frame.Width / 2, frame.Y + frame.Height / 2, g.W * 0.7, Palette.Accent, 0.18 * rise);
        g.Box(new Rect(frame.X - 10, frame.Y - 10, frame.Width + 20, frame.Height + 20), 46, Gfx.Solid(Palette.Raised), Gfx.Solid(Palette.Line), 3);
        using (g.Clip(frame, 36))
            g.Dc.DrawImage(shot, new Rect(frame.X + frame.Width / 2 - w * focusX, frame.Y + frame.Height / 2 - h * focusY, w, h));

        Scene.Toggles(g, new Rect(g.W * 0.06, g.H * 0.63, g.W * 0.88, g.H * 0.31), "Fortnite · Minecraft · Roblox",
            [("Mode Performance", B(30.5)), ("Limite de FPS sur ton écran", B(31.5)), ("Plein écran", B(32.5)), ("V-Sync coupée", B(33.5))], B(29.6));
    }

    // 36-40: the score climbs.
    private static void Score(Gfx g)
    {
        var p = Ease.OutCubic(Ease.Span(g.T, B(36.3), B(2.7)));
        var value = Ease.Lerp(48, 92, p);
        var cx = g.W / 2;
        var cy = g.H * 0.40;
        var appear = Ease.OutBack(Ease.Span(g.T, B(36), 0.4));
        using (g.At(cx, cy, Ease.Lerp(0.7, 1, Ease.Clamp(appear)), 0, Ease.Clamp(appear)))
        {
            var good = Ease.Span(value, 55, 30);
            var from = Palette.Mix(Palette.Accent, Palette.Good, good);
            var to = Palette.Mix(Palette.Accent2, Palette.Info, good);
            g.Glow(0, 0, 520, from, 0.25);
            g.Dc.DrawEllipse(null, new Pen(Gfx.Solid(Palette.Raised), 50), new Point(0, 0), 300, 300);
            g.Ring(0, 0, 300, 70, value / 100, Gfx.Solid(Palette.A(from, 0.25)));
            g.Ring(0, 0, 300, 50, value / 100, Gfx.Gradient(from, to, 45));
            g.Text(((int)Math.Round(value)).ToString(), 0, -20, 240, Gfx.Solid(Palette.Text));
            g.Text("/ 100", 0, 120, 50, Gfx.Solid(Palette.Muted), Gfx.Display);
        }
        var burst = Ease.Span(g.T, B(39), 0.6);
        if (burst is > 0 and < 1)
        {
            for (var k = 0; k < 16; k++)
            {
                var a = k * Math.PI / 8;
                var r0 = 360 + 120 * Ease.OutCubic(burst);
                var r1 = r0 + 70 * (1 - burst);
                g.Dc.DrawLine(new Pen(Gfx.Solid(Palette.A(Palette.Good, 1 - burst)), 8) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round },
                    new Point(cx + Math.Cos(a) * r0, cy + Math.Sin(a) * r0), new Point(cx + Math.Cos(a) * r1, cy + Math.Sin(a) * r1));
            }
        }
        var label = Ease.OutCubic(Ease.Span(g.T, B(36.6), 0.4));
        using (g.At(g.W / 2, g.H * 0.64, 1, 0, label))
        {
            g.Text("SCORE DE CONFIG", 0, 0, 64, Gfx.Solid(Palette.Text), Gfx.Display, 0.12);
            g.Text("Chaque frein trouvé, chaque réglage fait", 0, 80, 42, Gfx.Solid(Palette.Muted), Gfx.Body);
        }
    }

    // 40-44: the local AI answers.
    private static void Ai(Gfx g)
    {
        var head = Ease.OutCubic(Ease.Span(g.T, B(40), 0.4));
        using (g.At(g.W / 2, g.H * 0.15, 1, 0, head))
        {
            var chip = Gfx.Centered(0, 0, 560, 96);
            g.Box(chip, 48, Gfx.Solid(Palette.A(Palette.Violet, 0.18)), Gfx.Solid(Palette.A(Palette.Violet, 0.5)), 3);
            g.Text("IA LOCALE", 0, 0, 52, Gfx.Solid(Palette.Violet), Gfx.Display, 0.2);
            g.Text("Elle tourne sur ton PC, rien ne part sur internet", 0, 100, 36, Gfx.Solid(Palette.Muted), Gfx.Body);
        }
        const string question = "Pourquoi j'ai des chutes de FPS sur Minecraft ?";
        Scene.Bubble(g, Scene.Typed(question, g.T, B(40.2), B(1.4)), g.W * 0.94, g.H * 0.27, g.W * 0.78, 44, true, B(40.1));
        var replyAt = B(41.8);
        if (g.T >= replyAt && g.T < B(42.4))
        {
            // Typing dots.
            var box = new Rect(g.W * 0.06, g.H * 0.40, 220, 110);
            g.Box(box, 40, Gfx.Solid(Palette.Panel), Gfx.Solid(Palette.Line), 2);
            for (var k = 0; k < 3; k++)
            {
                var bounce = Math.Max(0, Math.Sin(g.T * 12 - k * 0.9)) * 14;
                g.Dc.DrawEllipse(Gfx.Solid(Palette.Muted), null, new Point(box.X + 62 + k * 48, box.Y + 55 - bounce), 11, 11);
            }
        }
        const string reply = "Ta distance d'affichage est à 32 chunks. Passe-la à 12 : c'est le plus gros gain. Je te propose le réglage, tu confirmes.";
        Scene.Bubble(g, Scene.Typed(reply, g.T, B(42.4), B(1.3)), g.W * 0.06, g.H * 0.40, g.W * 0.86, 44, false, B(42.4), "SHANKSITO AI");
    }

    // 44-48: nothing is final.
    private static void Safe(Gfx g)
    {
        var cy = g.H * 0.30;
        var appear = Ease.OutBack(Ease.Span(g.T, B(44), 0.5), 1.6);
        using (g.At(g.W / 2, cy, Ease.Clamp(appear), 0, Ease.Clamp(appear)))
        {
            g.Glow(0, 0, 340, Palette.Good, 0.3);
            g.Dc.DrawEllipse(Gfx.Solid(Palette.A(Palette.Good, 0.16)), new Pen(Gfx.Solid(Palette.A(Palette.Good, 0.6)), 6), new Point(0, 0), 170, 170);
            g.Ring(0, 0, 200, 8, 0.7, Gfx.Solid(Palette.Good), g.T * 140);
            using (g.At(0, 0, 1, -Ease.OutCubic(Ease.Span(g.T, B(44.3), 1.2)) * 360))
                g.Icon("\uE7A7", 0, 0, 150, Gfx.Solid(Palette.Good));
        }
        Scene.Slam(g, "TOUT EST", g.W / 2, g.H * 0.50, 140, Gfx.Solid(Palette.Text), B(44.5));
        Scene.Slam(g, "ANNULABLE", g.W / 2, g.H * 0.59, 170, Gfx.Gradient(Palette.Good, Palette.Info), B(45.5), Palette.Good);
        var cap = Ease.OutCubic(Ease.Span(g.T, B(46.4), 0.5));
        using (g.At(g.W / 2, g.H * 0.68, 1, 0, cap))
        {
            g.Text("Chaque réglage est sauvegardé", 0, 0, 44, Gfx.Solid(Palette.Muted), Gfx.Body);
            g.Text("avant d'être changé", 0, 60, 44, Gfx.Solid(Palette.Muted), Gfx.Body);
        }
    }

    // 48-53: free, link in bio.
    private void End(Gfx g)
    {
        var pop = Ease.OutBack(Ease.Span(g.T, B(48), 0.45), 2);
        g.Glow(g.W / 2, g.H * 0.19, 300, Palette.Accent, 0.3 * Ease.Clamp(pop));
        g.Logo(g.W / 2, g.H * 0.19 + Math.Sin(g.T * 2) * 6, 200 * pop);
        var name = Ease.OutCubic(Ease.Span(g.T, B(48.3), 0.4));
        using (g.At(g.W / 2, g.H * 0.295, 1, 0, name))
            g.Text("SHANKSITO TWEAKER", 0, 0, 76, Gfx.Solid(Palette.Text), Gfx.Display, 0.05);

        var free = Ease.Span(g.T, B(48.5), 0.01);
        if (free > 0)
        {
            var p = Ease.Span(g.T, B(48.5), 0.22);
            using (g.At(g.W / 2, g.H * 0.44, Ease.Lerp(1.8, 1, Ease.OutCubic(p)), 0, Ease.Clamp(p * 3)))
            {
                g.GlowText("GRATUIT", 0, 0, 250, Palette.Accent, Gfx.Display, 0, 1.2);
                Scene.Shine(g, "GRATUIT", 0, 0, 250, Gfx.Brand, B(49.5));
            }
        }
        var sub = Ease.OutCubic(Ease.Span(g.T, B(49), 0.4));
        using (g.At(g.W / 2, g.H * 0.525, 1, 0, sub))
            g.Text("Sans compte · sans pub", 0, 0, 48, Gfx.Solid(Palette.Muted), Gfx.Body);

        var link = Ease.OutBack(Ease.Span(g.T, B(49.8), 0.45));
        using (g.At(g.W / 2, g.H * 0.66, Ease.Clamp(link), 0, Ease.Clamp(link)))
        {
            var pill = Gfx.Centered(0, 0, 700, 140);
            g.Box(pill, 70, Gfx.Brand);
            g.Box(pill, 70, null, Gfx.Gradient(Palette.A(Colors.White, 0.4), Palette.A(Colors.White, 0), 90), 3);
            g.Text("LIEN DANS LA BIO", 0, 0, 62, Brushes.White, Gfx.Display, 0.05);
            var bounce = Math.Abs(Math.Sin(g.T * 5)) * 26;
            g.Icon("\uE70D", 0, 140 + bounce, 70, Gfx.Solid(Palette.Text));
        }
        // The eight logos pop in, two rows of four.
        for (var i = 0; i < GameList.Length; i++)
        {
            var p = Ease.OutBack(Ease.Span(g.T, B(50.3) + i * 0.06, 0.4), 1.8);
            if (p <= 0) continue;
            var x = g.W * (0.14 + (i % 4) * 0.24);
            var y = g.H * (0.80 + (i / 4) * 0.075);
            var logo = assets.Logo(GameList[i].Key, 220, 92);
            using (g.At(x, y, Ease.Clamp(p), 0, Ease.Clamp(p)))
                g.Picture(logo, 0, 0);
        }
        var os = Ease.OutCubic(Ease.Span(g.T, B(51), 0.5));
        using (g.At(g.W / 2, g.H * 0.94, 1, 0, os))
            g.Text("WINDOWS 10 & 11", 0, 0, 34, Gfx.Solid(Palette.A(Palette.Muted, 0.7)), Gfx.Condensed, 0.3);
    }
}
