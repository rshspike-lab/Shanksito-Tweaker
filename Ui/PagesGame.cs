using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Threading;
using ShanksitoTweaker.Core;
using ShanksitoTweaker.Ui;
using static ShanksitoTweaker.Ui.W;

namespace ShanksitoTweaker;

public sealed partial class Shell
{
    private UIElement SessionPage()
    {
        var d = _state.Data;
        var page = W.Page("Session de jeu", $"Vérifie que tout est prêt, ferme ce qui gêne, lance ton jeu. GPU et ping sont suivis tout seuls pendant tes parties, sur les {Games.SupportedCount} jeux pris en charge, tant que Shanksito Tweaker reste ouvert.");

        page.Children.Add(Heading("Prêt à jouer ?"));
        var checks = new UniformGrid { Columns = 2 };
        void Check(string label, bool ok, string detail)
        {
            var row = new DockPanel();
            var mark = Badge(ok ? "\uE73E" : "\uE7BA", ok ? "Good" : "Warn", 30).With(b => b.Margin = new Thickness(0, 0, 12, 0));
            row.Children.Add(mark);
            row.Children.Add(Line(label, detail));
            checks.Children.Add(Card(row).With(c => c.Margin = new Thickness(0, 0, 10, 10)));
        }

        var (ram, _) = Memory.Status();
        var screen = d.GameDisplay;
        Check("Sur secteur", !d.OnBattery, d.OnBattery ? "Branche le chargeur, le GPU est bridé" : "Puissance complète");
        Check("Écran au maximum", screen is null || screen.Current >= screen.Max, screen is null ? "Écran non détecté" : $"{screen.Current} Hz sur {screen.Max} Hz");
        Check("Pas de VPN", d.Net?.Vpn is null, d.Net?.Vpn ?? "Trajet direct");
        Check("Connexion filaire", d.Net is { WiFi: false }, d.Net is null ? "Aucune connexion" : d.Net.WiFi ? "Wi-Fi : préfère le câble" : "Ethernet");
        Check("RAM disponible", ram < 70, $"{ram} % utilisés");
        Check("GPU reposé", d.Gpu is null || d.Gpu.Temp < 80, d.Gpu is null ? "Mesure indisponible" : $"{d.Gpu.Temp:0} °C");
        page.Children.Add(checks);

        var apps = GameSession.Scan();
        var boxes = new List<(CheckBox Box, RunningApp App)>();
        var list = new StackPanel();
        foreach (var app in apps)
        {
            CheckBox box = Switch(app.Default);
            boxes.Add((box, app));
            DockPanel.SetDock(box, Dock.Right);
            var row = new DockPanel();
            row.Children.Add(box);
            row.Children.Add(Line(app.Label, app.GracefulOnly ? $"{app.Megabytes:0} Mo · fermeture douce, sauvegarde ton travail avant" : $"{app.Megabytes:0} Mo"));
            list.Children.Add(Card(row));
        }

        // A game started through Steam or Epic needs its launcher: closing it right before would race the launch.
        async Task CloseChosen(string? keep = null)
        {
            var chosen = boxes.Where(b => b.Box.IsChecked == true && b.App.Label != keep).Select(b => b.App).ToList();
            if (chosen.Count == 0) return;
            var freed = chosen.Sum(a => a.Megabytes);
            SetStatus("Fermeture des applis…");
            var results = await Task.Run(() => chosen.Select(GameSession.Close).ToList());
            _state.ClosedApps.AddRange(results.Select(r => r.Path).OfType<string>());
            var left = results.Sum(r => r.Left);
            SetStatus($"Environ {freed:0} Mo libérés{(left > 0 ? $", {left} processus encore ouverts" : "")}.");
        }

        var client = GameLauncher.RiotClient();
        var launchers = new List<(string Key, string Label, string? Keep, Func<bool> Start)>();
        if (client is not null && (d.Valo.Found || ValorantFiles.GameExe() is not null)) launchers.Add(("valorant", "Valorant", null, () => { GameLauncher.LaunchValorant(client); return true; }));
        if (d.FortniteInstalled) launchers.Add(("fortnite", "Fortnite", GameSession.EpicLabel, () => { GameLauncher.LaunchFortnite(); return true; }));
        foreach (var game in d.Library.Where(g => g.Installed && g.Launch is not null))
            launchers.Add((game.Key, game.Label, game.KeepOpen, () => GameLauncher.Launch(game)));

        page.Children.Add(Heading("Préparer et lancer"));
        if (launchers.Count == 0)
            page.Children.Add(Text("Aucun jeu à lancer d'ici : lance ton jeu toi-même, la surveillance s'active quand même.", 12.5, "Warn").With(t => t.Margin = new Thickness(0, 0, 0, 8)));
        var games = new WrapPanel { Margin = new Thickness(0, 0, 0, 4) };
        foreach (var (key, label, keep, start) in launchers)
        {
            var launch = Btn(label, async () =>
            {
                await CloseChosen(keep);
                SetStatus(start() ? $"{label} se lance. Bon jeu." : $"{label} : lancement impossible d'ici, ouvre ton launcher.");
                Show("session");
            });
            // The game's own logo on the button, with a play mark.
            var face = new StackPanel { Orientation = Orientation.Horizontal };
            face.Children.Add(Icon("player-play", 16, "Neon").With(i => i.Margin = new Thickness(0, 0, 10, 0)));
            face.Children.Add(Icons.LogoBox(key, label, 118, 24));
            launch.Content = face;
            launch.Padding = new Thickness(14, 10, 16, 10);
            games.Children.Add(launch);
        }
        page.Children.Add(games);
        var buttons = new List<UIElement>();
        var reopen = Btn($"Rouvrir mes applis ({_state.ClosedApps.Distinct().Count()})", () =>
        {
            foreach (var path in _state.ClosedApps.Distinct()) GameLauncher.OpenUnelevated(path);
            _state.ClosedApps.Clear();
            Show("session");
        });
        reopen.IsEnabled = _state.ClosedApps.Count > 0;
        buttons.Add(Btn("Fermer seulement", async () =>
        {
            await CloseChosen();
            Show("session");
        }));
        buttons.Add(reopen);
        buttons.Add(Btn("Actualiser", () => Show("session"), false, "\uE895"));
        page.Children.Add(Toolbar([.. buttons]));

        page.Children.Add(Heading("Applis à fermer"));
        page.Children.Add(Text("Riot, Vanguard, Easy Anti-Cheat et Windows ne sont jamais touchés. Epic reste ouvert quand tu lances Fortnite.", 12.5, "Muted").With(t => t.Margin = new Thickness(0, -2, 0, 10)));
        if (apps.Count == 0) page.Children.Add(Text("Aucune appli connue en fond.", 13, "Muted"));
        page.Children.Add(list);

        if (d.Matches.Count > 0) page.Children.Add(Heading("Dernières parties"));
        foreach (var match in d.Matches.Take(5)) page.Children.Add(MatchCard(match));
        return page;
    }

    private static Border MatchCard(MatchReport m)
    {
        var stack = new StackPanel();
        var head = new WrapPanel();
        head.Children.Add(Display(m.Game, 17));
        head.Children.Add(Pill($"{m.Minutes:0} min", "Info"));
        head.Children.Add(Text($"{m.Start:dd/MM à HH:mm}", 12, "Faint").With(t => t.Margin = new Thickness(10, 3, 0, 0)));
        stack.Children.Add(head);
        var stats = new WrapPanel { Margin = new Thickness(0, 8, 0, 0) };
        void Stat(string glyph, string text)
        {
            var item = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 18, 4) };
            item.Children.Add(Icon(glyph, 13, "Accent").With(i => i.Margin = new Thickness(0, 0, 7, 0)));
            item.Children.Add(Text(text, 12.5, "Muted"));
            stats.Children.Add(item);
        }
        Stat("\uE9CA", $"GPU {m.AvgTemp:0} °C, max {m.MaxTemp:0}");
        Stat("\uE9D9", $"charge {m.AvgUtil:0} % · {m.AvgClock:0} MHz · {m.AvgPower:0} W");
        Stat("\uE839", $"ping {m.PingAvg:0} ms, max {m.PingMax:0} · {m.Spikes} pics · perte {m.LossPct:0.#} %");
        stack.Children.Add(stats);
        stack.Children.Add(Text(m.Verdict, 13, "Text").With(t => t.Margin = new Thickness(0, 6, 0, 0)));
        return Card(stack);
    }

    private UIElement ValorantPage()
    {
        var v = _state.Data.Valo;
        var page = GameHead("valorant", "Valorant", "Ces réglages sont synchronisés par Riot : ils se changent dans le jeu, jamais dans un fichier. Règle, quitte le jeu, puis clique Analyser.");
        page.Children.Add(Toolbar(Btn("Analyser", () => Rescan("valorant"), true, "\uE895")));

        void Check(string label, string want, string? seen, bool? ok) => page.Children.Add(SettingRow(label, want, seen, ok));

        var limit = v.LimitAlways is null ? null : v.LimitAlways == true ? $"activée, {v.MaxAlways:0} FPS" : "désactivée";
        var windows = TweaksFor("valorant");
        if (windows.Count > 0)
        {
            page.Children.Add(Heading("Réglages Windows pour Valorant"));
            foreach (var tweak in windows) page.Children.Add(TweakRow(tweak));
        }
        page.Children.Add(Heading("Vidéo > Général"));
        Check("Limiter les FPS en permanence", "Désactivé, ou au-dessus de ta fréquence d'écran", limit, v.LimitAlways is null ? null : v.LimitAlways == false || v.MaxAlways > 144);
        Check("Mode d'affichage", "Plein écran", v.FullscreenMode is null ? null : v.FullscreenMode == 0 ? "plein écran" : "fenêtré", v.FullscreenMode is null ? null : v.FullscreenMode == 0);
        var native = _state.Data.GameDisplay is { } display ? $"{display.Width}x{display.Height}" : "";
        Check("Résolution", native.Length == 0 ? "Résolution native de ton écran" : native, v.Resolution, v.Resolution == native && native.Length > 0 ? true : null);
        Check("V-Sync", "Désactivé", v.VSync is null ? null : v.VSync == true ? "activé" : "désactivé", v.VSync is null ? null : v.VSync == false);
        page.Children.Add(Heading("Vidéo > Qualité des graphismes"));
        Check("Rendu multithread", "Activé (gros gain à partir de 4 cœurs)", null, null);
        Check("Matériaux, Textures, Détails, Interface", "Bas", null, null);
        Check("Vignette, Anticrénelage (MSAA)", "Désactivé / Aucun", null, null);
        Check("Filtrage anisotrope", "1x", null, null);
        Check("Améliorer la clarté, Bloom, Distorsion, Ombres", "Désactivé", null, null);
        if (_state.Data.HasNvidia)
        {
            Check("NVIDIA Reflex", _state.Data.IsLaptop ? "Activé (sans Boost : le portable chauffe moins)" : "Activé", null, null);
            page.Children.Add(Heading("Panneau de configuration NVIDIA"));
            Check("Taux de rafraîchissement maximal", "Désactivé (peut aussi brider les FPS)", null, null);
            Check("Mode de gestion de l'alimentation", "Performances maximales pour Valorant seulement (Paramètres de programme), pas en global : sinon le GPU chauffe au repos", null, null);
            Check("Synchronisation verticale", "Désactivée", null, null);
        }
        page.Children.Add(Heading("Général > Réseau"));
        Check("Mise en mémoire tampon réseau", "Minimum (à monter d'un cran seulement si les tirs saccadent)", null, null);
        Check("Graphiques des stats réseau", "Affiche Ping réseau et Perte de paquets pour voir le vrai ping", null, null);
        return page;
    }

    private static Border SettingRow(string label, string want, string? seen, bool? ok)
    {
        var row = new DockPanel();
        var (mark, color, glyph) = ok switch
        {
            true => ("OK", "Good", "\uE73E"),
            false => ("À changer", "Accent", "\uE7BA"),
            _ => ("À vérifier", "Muted", "\uE946"),
        };
        var tag = Pill(mark, color).With(p => p.Margin = new Thickness(16, 0, 0, 0));
        DockPanel.SetDock(tag, Dock.Right);
        row.Children.Add(tag);
        row.Children.Add(Badge(glyph, color, 30).With(b => b.Margin = new Thickness(0, 0, 14, 0)));
        row.Children.Add(Line(label, seen is null ? want : $"{want}  ·  détecté : {seen}"));
        return Card(row);
    }

    /// <summary>Tweaks tied to one game: its settings file, plus its Windows and network rows.</summary>
    private List<Tweak> TweaksFor(string key) =>
        _state.Data.GameTweaks.Where(t => t.Group.Equals(GameGroup(key), StringComparison.OrdinalIgnoreCase))
            .Concat(_state.Data.GameWindows.Concat(_state.Data.Network).Where(t => t.Id.EndsWith("_" + key, StringComparison.Ordinal)))
            .ToList();

    /// <summary>Each game's neon tint, for the glow behind its logo.</summary>
    private static string GameColor(string key) => key switch
    {
        "valorant" or "apex" => "Accent",
        "fortnite" or "rocketleague" => "Info",
        "minecraft" => "Good",
        "roblox" => "Neon",
        "lol" => "Warn",
        "cs2" => "Accent2",
        _ => "Violet",
    };

    /// <summary>The game's logo on a soft halo of its color.</summary>
    private static Grid LogoPlate(string key, string label, double width, double height, double logoWidth, double logoHeight)
    {
        var plate = new Grid { Width = width, Height = height };
        // Fades out before the edges, so no box shows around the logo.
        var glow = new RadialGradientBrush { RadiusX = 0.5, RadiusY = 0.5 };
        glow.GradientStops.Add(new GradientStop(Tint(GameColor(key), 0x42).Color, 0));
        glow.GradientStops.Add(new GradientStop(Tint(GameColor(key), 0x14).Color, 0.55));
        glow.GradientStops.Add(new GradientStop(Tint(GameColor(key), 0).Color, 1));
        glow.Freeze();
        plate.Children.Add(new Border { Background = glow });
        plate.Children.Add(Icons.LogoBox(key, label, logoWidth, logoHeight).With(l => l.HorizontalAlignment = HorizontalAlignment.Center));
        return plate;
    }

    /// <summary>Game page head: the logo as the title, then the intro.</summary>
    private static StackPanel GameHead(string key, string label, string intro)
    {
        var page = new StackPanel();
        var head = LogoPlate(key, label, 420, 120, 360, 92).With(p =>
        {
            p.HorizontalAlignment = HorizontalAlignment.Left;
            p.Margin = new Thickness(-24, -6, 0, 6);
        });
        page.Children.Add(head);
        page.Children.Add(Text(intro, 13.5, "Muted").With(t =>
        {
            t.Margin = new Thickness(0, 0, 0, 20);
            t.MaxWidth = 860;
            t.HorizontalAlignment = HorizontalAlignment.Left;
            t.LineHeight = 20;
        }));
        return page;
    }

    private static string GameGroup(string key) => key switch
    {
        "minecraft" => "Minecraft",
        "roblox" => "Roblox",
        "fortnite" => "Fortnite",
        _ => key,
    };

    private UIElement GamesPage()
    {
        var d = _state.Data;
        var page = W.Page("Mes jeux", $"{Games.SupportedCount} jeux pris en charge. Chaque jeu a sa page : ce qui est détecté, ce que l'app règle pour toi dans Windows, et ce qui se règle dans le jeu.");
        var cards = new List<(bool Installed, string Key, string Label, string Glyph, string Platform, string Summary, Genre Genre)>();
        string Summary(string key, bool installed, bool canWrite)
        {
            if (!installed) return "Pas trouvé sur ce PC : conseils seulement.";
            var open = TweaksFor(key).Count(t => t.Recommended && !_state.IsApplied(t));
            if (open > 0) return $"{open} réglage{(open > 1 ? "s" : "")} conseillé{(open > 1 ? "s" : "")} à appliquer";
            return canWrite ? "Tout est réglé" : "Réglages Windows faits, le reste se règle en jeu";
        }
        var valorant = d.Valo.Found || ValorantFiles.GameExe() is not null;
        cards.Add((valorant, "valorant", "Valorant", "\uE790", "Riot", Summary("valorant", valorant, false), Genre.Shooter));
        var fortnite = d.FortniteInstalled || d.Fortnite.Found;
        cards.Add((fortnite, "fortnite", "Fortnite", "\uE945", "Epic", Summary("fortnite", fortnite, true), Genre.Shooter));
        foreach (var game in d.Library)
        {
            var glyph = GamePages.First(p => p.Key == game.Key).Icon;
            cards.Add((game.Installed, game.Key, game.Label, glyph, game.Installed ? game.Platform : "", Summary(game.Key, game.Installed, game.FileTweaks.Count > 0), game.Genre));
        }

        var installedCount = cards.Count(c => c.Installed);
        page.Children.Add(Heading(installedCount == 0 ? "Aucun jeu trouvé sur ce PC" : $"Sur ce PC · {installedCount}"));
        var grid = new UniformGrid { Columns = 2 };
        foreach (var (installed, key, label, _, platform, summary, _) in cards.Where(c => c.Installed))
        {
            var row = new DockPanel();
            row.Children.Add(LogoPlate(key, label, 196, 82, 168, 54).With(p =>
            {
                p.Margin = new Thickness(-6, -4, 16, -4);
                if (!installed) p.Opacity = 0.5;
            }));
            var open = Btn(installed ? "Optimiser" : "Voir", () => Show(key), installed, installed ? "bolt" : "arrow-right");
            open.Margin = new Thickness(10, 0, 0, 0);
            open.VerticalAlignment = VerticalAlignment.Center;
            DockPanel.SetDock(open, Dock.Right);
            row.Children.Add(open);
            var text = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            var head = new WrapPanel();
            head.Children.Add(Text(label, 14.5, "Text", true));
            head.Children.Add(Pill(installed ? platform : "pas installé", installed ? "Good" : "Muted"));
            text.Children.Add(head);
            text.Children.Add(Text(summary, 12.5, summary.Contains("à appliquer") ? "Warn" : "Muted").With(t => t.Margin = new Thickness(0, 5, 0, 0)));
            row.Children.Add(text);
            grid.Children.Add(Card(row).With(c => c.Margin = new Thickness(0, 0, 10, 10)));
        }
        page.Children.Add(grid);

        // Everything else the app knows, by kind of game: one click opens the guide.
        foreach (var genre in cards.Where(c => !c.Installed).GroupBy(c => c.Genre).OrderBy(g => g.Key))
        {
            page.Children.Add(Heading($"{GameCatalog.GenreLabel(genre.Key)} · {genre.Count()}"));
            var chips = new WrapPanel();
            foreach (var (_, key, label, _, _, _, g) in genre.OrderBy(c => c.Label))
            {
                var chip = Btn(label, () => Show(key), false, GenreIcon(g));
                chip.Padding = new Thickness(13, 8, 15, 8);
                chips.Children.Add(chip);
            }
            page.Children.Add(chips);
        }
        page.Children.Add(Text("L'app n'écrit que dans les fichiers de réglages de Fortnite, Minecraft Java et Roblox, jeu fermé, après les avoir lus et sauvegardés. Les autres jeux gardent leurs réglages en ligne ou dans un format non vérifié : l'app règle Windows pour eux et te dit quoi changer en jeu.", 12.5, "Faint")
            .With(t => t.Margin = new Thickness(0, 10, 0, 0)));
        return page;
    }

    private UIElement GamePage(GameInfo game)
    {
        var page = GameHead(game.Key, game.Label, game.Intro);
        var tweaks = TweaksFor(game.Key);
        var running = game.FileTweaks.Count > 0 && GameWatcher.GameRunning(game.Label);
        var buttons = new List<UIElement>();
        if (tweaks.Count > 0)
            buttons.Add(Btn("Appliquer les conseillés", () => ApplyAll(tweaks, game.Key), true, "\uE73E").With(b => b.IsEnabled = !running));
        if (game.Installed && game.Launch is not null)
            buttons.Add(Btn($"Lancer {game.Label}", () => SetStatus(GameLauncher.Launch(game) ? $"{game.Label} se lance. Bon jeu." : "Lancement impossible d'ici : ouvre ton launcher."), tweaks.Count == 0, "\uE768"));
        buttons.Add(Btn("Analyser", () => Rescan(game.Key), false, "\uE895"));
        page.Children.Add(Toolbar([.. buttons]));

        var chips = new WrapPanel { Margin = new Thickness(0, 0, 0, 6) };
        chips.Children.Add(Chip(game.Installed ? "\uE73E" : "\uE711", game.Installed ? $"Installé · {game.Platform}" : "Pas trouvé sur ce PC"));
        if (game.SettingsFile is not null) chips.Children.Add(Chip("\uE8B7", Path.GetFileName(game.SettingsFile)));
        if (game.Exes.Count > 1) chips.Children.Add(Chip("\uE950", $"{game.Exes.Count} exe suivis"));
        page.Children.Add(chips);
        if (running)
            page.Children.Add(Text($"{game.Label} est ouvert : ferme-le avant de changer ses réglages, sinon il les écrase en quittant.", 12.5, "Warn").With(t => t.Margin = new Thickness(0, 0, 0, 8)));

        if (game.Detected.Count > 0)
        {
            page.Children.Add(Heading(game.SettingsFile is { } file ? $"Détecté · modifié le {File.GetLastWriteTime(file):dd/MM à HH:mm}" : "Détecté"));
            foreach (var x in game.Detected) page.Children.Add(SettingRow(x.Label, x.Want, x.Seen, x.Ok));
        }
        if (tweaks.Count > 0)
        {
            page.Children.Add(Heading("Réglages à appliquer"));
            foreach (var tweak in tweaks) page.Children.Add(TweakRow(tweak));
        }
        if (game.InGame.Count > 0)
        {
            page.Children.Add(Heading("Dans le jeu"));
            foreach (var item in game.InGame) page.Children.Add(SettingRow(item.Label, item.Want, null, null));
        }
        if (game.Advice.Count > 0)
        {
            page.Children.Add(Heading("Conseils"));
            foreach (var item in game.Advice)
            {
                var row = new DockPanel();
                row.Children.Add(Badge("\uE945", "Info", 30).With(b => b.Margin = new Thickness(0, 0, 14, 0)));
                row.Children.Add(Line(item.Label, item.Want));
                page.Children.Add(Card(row));
            }
        }
        return page;
    }

    private UIElement FortnitePage()
    {
        var d = _state.Data;
        var f = d.Fortnite;
        var page = GameHead("fortnite", "Fortnite", "Fortnite range ses réglages vidéo dans un fichier sur ce PC : Shanksito Tweaker peut les changer quand le jeu est fermé. Chaque changement est sauvegardé et annulable dans Historique.");
        var running = FortniteFiles.Running();
        page.Children.Add(Toolbar(
            Btn("Appliquer les conseillés", () => ApplyAll(d.FortniteTweaks, "fortnite"), true, "\uE73E").With(b => b.IsEnabled = f.Found && !running),
            Btn("Analyser", () => Rescan("fortnite"), false, "\uE895")));
        if (running)
            page.Children.Add(Text("Fortnite est ouvert : ferme-le avant de changer ses réglages, sinon il les écrase en quittant.", 12.5, "Warn").With(t => t.Margin = new Thickness(0, 0, 0, 8)));
        if (!f.Found)
        {
            page.Children.Add(Text(d.FortniteInstalled ? "Lance Fortnite une fois : son fichier de réglages n'existe pas encore." : "Fortnite introuvable sur ce PC.", 13, "Muted"));
            return page;
        }

        void Check(string label, string want, string? seen, bool? ok) => page.Children.Add(SettingRow(label, want, seen, ok));
        var hz = d.GameDisplay?.Max ?? 0;
        page.Children.Add(Heading($"Détecté dans le fichier · modifié le {f.SavedAt:dd/MM à HH:mm}"));
        Check("Mode de rendu", "Performance", f.RenderLabel, f.PerformanceMode);
        var cap = f.FrameRateLimit;
        Check("Limite de FPS", hz > 0 ? $"{hz} : la fréquence de ton écran" : "La fréquence de ton écran",
            cap is null ? null : cap == 0 ? "illimitée" : $"{cap:0}",
            cap is null || hz == 0 || cap == 0 ? null : cap >= hz - 0.5);
        Check("Mode d'affichage", "Plein écran",
            f.FullscreenMode switch { 0 => "plein écran", 1 => "fenêtré plein écran", 2 => "fenêtré", _ => null },
            f.FullscreenMode is null ? null : f.FullscreenMode == 0);
        Check("V-Sync", "Désactivée", f.VSync is null ? null : f.VSync == true ? "activée" : "désactivée", f.VSync is null ? null : f.VSync == false);
        var native = d.GameDisplay is { } display ? $"{display.Width}x{display.Height}" : "";
        Check("Résolution", native.Length == 0 ? "Résolution native de ton écran" : native, f.Resolution, f.Resolution == native && native.Length > 0 ? true : null);

        page.Children.Add(Heading("Réglages à appliquer"));
        foreach (var tweak in TweaksFor("fortnite")) page.Children.Add(TweakRow(tweak));

        page.Children.Add(Heading("Dans le jeu"));
        Check("Enregistrer les replays", "Désactivé : l'enregistrement tourne en fond pendant toute la partie et prend du CPU", null, null);
        Check("Distance d'affichage", "Moyenne ou Lointaine : assez pour voir les joueurs de loin", null, null);
        Check("Résolution 3D", "100 % : en dessous, l'image devient floue pour peu de FPS en plus", null, null);
        Check("Afficher les FPS", "Activé, pour vérifier en partie que tu tiens ta limite", null, null);
        if (d.HasNvidia)
        {
            Check("NVIDIA Reflex", d.IsLaptop ? "Activé (sans Boost : le portable chauffe moins)" : "Activé + Boost", null, null);
            page.Children.Add(Heading("Panneau de configuration NVIDIA"));
            Check("Mode de gestion de l'alimentation", "Performances maximales pour Fortnite seulement (Paramètres de programme), pas en global : sinon le GPU chauffe au repos", null, null);
            Check("Synchronisation verticale", "Désactivée", null, null);
        }
        page.Children.Add(Heading("Hors de Windows"));
        Check("BIOS", "Profil XMP (ou DOCP / EXPO) activé pour la RAM. Sur Ryzen, le Curve Optimizer aide aussi. Ça se règle soi-même : l'app ne touche pas au BIOS", null, null);
        return page;
    }

    private UIElement PerfPage()
    {
        var data = _state.Data;
        var page = W.Page("Performances", "Mesuré par Valorant lui-même à chaque round. Les traits pointillés marquent une session où tes réglages ont changé.");
        page.Children.Add(Toolbar(Btn("Analyser les logs", () => Rescan("perf"), true, "\uE895")));

        var sessions = data.Sessions.TakeLast(14).ToList();
        if (sessions.Count == 0)
        {
            page.Children.Add(Text("Aucune session trouvée.", 13, "Muted"));
        }
        else
        {
            var journal = Journal.Read();
            var chart = new StackPanel();
            chart.Children.Add(Label("FPS moyens par session · Valorant").With(t => t.Margin = new Thickness(0, 0, 0, 8)));
            chart.Children.Add(new LineChart
            {
                Height = 190,
                Values = sessions.Select(s => s.AvgFps).ToList(),
                Labels = sessions.Select(s => s.Start.ToString("dd/MM")).ToList(),
                Marks = Journal.ChangedSessions(sessions, journal),
            });
            page.Children.Add(Card(chart));
            AddComparison(page, data.Sessions, journal);

            page.Children.Add(Heading("Détail par session"));
            page.Children.Add(Card(SessionTable(sessions.AsEnumerable().Reverse().Take(10).ToList())));
        }

        if (!data.HasNvidia)
        {
            page.Children.Add(Text("La mesure GPU en direct n'existe que sur carte NVIDIA.", 12.5, "Muted").With(t => t.Margin = new Thickness(0, 8, 0, 0)));
            return page;
        }

        page.Children.Add(Heading("GPU en direct"));
        page.Children.Add(Text("Enregistre pendant une partie pour savoir si ça bloque côté GPU, CPU ou chaleur. Passe par nvidia-smi, rien n'approche le jeu.", 12.5, "Muted").With(t => t.Margin = new Thickness(0, 0, 0, 10)));
        var live = new UniformGrid { Columns = 5 };
        var temp = Display("-", 26);
        var util = Display("-", 26);
        var clock = Display("-", 26);
        var power = Display("-", 26);
        var vram = Display("-", 26);
        foreach (var (label, value) in new[] { ("Température", temp), ("Charge", util), ("Fréquence", clock), ("Puissance", power), ("VRAM", vram) })
        {
            var stack = new StackPanel();
            stack.Children.Add(Label(label));
            stack.Children.Add(value.With(v => v.Margin = new Thickness(0, 6, 0, 0)));
            live.Children.Add(Card(stack).With(c => c.Margin = new Thickness(0, 0, 10, 10)));
        }
        page.Children.Add(live);
        var limiter = Text("Bridage actif : -", 12.5, "Muted");
        page.Children.Add(limiter);
        var verdict = Text("", 13.5, "Text", true).With(t => t.Margin = new Thickness(0, 10, 0, 0));
        var record = new Button { Content = "Enregistrer", Margin = new Thickness(0, 6, 0, 0), HorizontalAlignment = HorizontalAlignment.Left };
        record.Click += (_, _) =>
        {
            if (_recording is null)
            {
                _recording = [];
                record.Content = "Arrêter";
                verdict.Text = "Enregistrement…";
                return;
            }
            verdict.Text = GpuVerdict(_recording);
            _recording = null;
            record.Content = "Enregistrer";
        };
        page.Children.Add(record);
        page.Children.Add(verdict);

        void Tick()
        {
            var sys = _state.Sys;
            Task.Run(() => Gpu.Sample(sys)).ContinueWith(t => Dispatcher.Invoke(() =>
            {
                if (t.Result is not { } s) return;
                temp.Text = $"{s.Temp:0} °C";
                util.Text = $"{s.Util:0} %";
                clock.Text = $"{s.Clock:0} MHz";
                power.Text = $"{s.Power:0} W";
                vram.Text = $"{s.MemUsed / 1024:0.0} / {s.MemTotal / 1024:0.0} Go";
                limiter.Text = "Bridage actif : " + s.ThrottleText;
                _recording?.Add(s);
            }));
        }
        // Every 2 s: spawning nvidia-smi faster can itself cause small hitches in game.
        _monitor = new DispatcherTimer { Interval = TimeSpan.FromSeconds(2) };
        _monitor.Tick += (_, _) => Tick();
        _monitor.Start();
        return page;
    }

    /// <summary>Compares what was measured before Shanksito Tweaker touched anything with the latest session.</summary>
    private void AddComparison(StackPanel page, List<PerfSession> sessions, List<JournalEntry> journal)
    {
        if (journal.Count == 0) return;
        var first = journal.Min(e => e.When);
        var before = sessions.Where(s => s.Start < first).ToList();
        var after = sessions.LastOrDefault(s => s.Start > first);
        if (before.Count == 0) return;
        if (after is null)
        {
            page.Children.Add(Text("Joue une partie : la comparaison avant / après apparaîtra ici.", 13, "Muted").With(t => t.Margin = new Thickness(0, 0, 0, 8)));
            return;
        }

        double Avg(Func<PerfSession, double> f) => before.Sum(s => f(s) * s.Frames) / before.Sum(s => s.Frames);
        page.Children.Add(Heading("Avant Shanksito Tweaker / dernière session"));
        var row = new UniformGrid { Columns = 4 };
        void Delta(string label, double was, double now, string unit, bool higherIsBetter)
        {
            var better = higherIsBetter ? now > was : now < was;
            row.Children.Add(Tile(label, $"{now:0}{unit}", now.Equals(was) ? "Text" : better ? "Good" : "Accent", $"avant {was:0}{unit}"));
        }
        Delta("FPS moyens", Avg(s => s.AvgFps), after.AvgFps, "", true);
        Delta("Images sous 120 FPS", Avg(s => s.PctUnder120), after.PctUnder120, " %", false);
        Delta("CPU en fond", Avg(s => s.SystemCpu), after.SystemCpu, " %", false);
        Delta("RAM utilisée", Avg(s => s.MemoryPct), after.MemoryPct, " %", false);
        page.Children.Add(row);

        var bars = new StackPanel();
        bars.Children.Add(Label("Répartition des images"));
        void Bar(string label, double under120, double to144, double over240)
        {
            bars.Children.Add(Text(label, 12, "Muted").With(t => t.Margin = new Thickness(0, 8, 0, 3)));
            bars.Children.Add(StackBar((under120, "Accent"), (to144, "Warn"), (100 - under120 - to144 - over240, "Info"), (over240, "Good")));
        }
        Bar("Avant", Avg(s => s.PctUnder120), Avg(s => s.PctUnder144 - s.PctUnder120), Avg(s => s.PctOver240));
        Bar("Dernière session", after.PctUnder120, after.PctUnder144 - after.PctUnder120, after.PctOver240);
        var legend = new WrapPanel { Margin = new Thickness(0, 8, 0, 0) };
        foreach (var (text, color) in new[] { ("sous 120", "Accent"), ("120-144", "Warn"), ("144-240", "Info"), ("plus de 240", "Good") })
        {
            legend.Children.Add(new Border { Width = 10, Height = 10, CornerRadius = new CornerRadius(2), Background = B(color), Margin = new Thickness(0, 0, 5, 0), VerticalAlignment = VerticalAlignment.Center });
            legend.Children.Add(Text(text, 11.5, "Muted").With(t => t.Margin = new Thickness(0, 0, 14, 0)));
        }
        bars.Children.Add(legend);
        page.Children.Add(Card(bars));
    }

    private static string GpuVerdict(List<GpuSample> samples)
    {
        var busy = samples.Where(s => s.Util >= 30).ToList();
        if (busy.Count < 5) return "Pas assez de charge enregistrée : lance une partie pendant l'enregistrement.";
        var util = busy.Average(s => s.Util);
        var temp = busy.Max(s => s.Temp);
        var clock = busy.Average(s => s.Clock);
        var power = busy.Average(s => s.Power);
        var thermal = busy.Count(s => (s.Throttle & 0x68) != 0) * 100.0 / busy.Count;
        var summary = $"{busy.Count * 2} s : charge {util:0} %, {clock:0} MHz, {power:0} W, max {temp:0} °C. ";
        if (thermal >= 10 || temp >= 87) return summary + "Verdict : CHALEUR. Le GPU se bride, c'est le cooling qui limite.";
        if (util >= 92) return summary + "Verdict : GPU à fond. Baisse les réglages graphiques ou vérifie le mode Turbo.";
        if (util < 80) return summary + "Verdict : GPU pas saturé. Si les FPS restent bas sans limite, c'est le CPU ou l'arrière-plan.";
        return summary + "Verdict : équilibré entre CPU et GPU.";
    }

    private static Grid SessionTable(List<PerfSession> sessions)
    {
        string[] heads = ["Date", "Rounds", "FPS moy.", "< 120 FPS", "GPU ms", "CPU fond", "RAM"];
        var grid = new Grid();
        foreach (var _ in heads) grid.ColumnDefinitions.Add(new ColumnDefinition());
        grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

        void Cell(int row, int col, string text, string color = "Text", bool bold = false)
        {
            var cell = Text(text, 12.5, color, bold).With(t => t.Margin = new Thickness(0, 3, 0, 3));
            SetRow(cell, row);
            SetColumn(cell, col);
            grid.Children.Add(cell);
        }

        for (var c = 0; c < heads.Length; c++) Cell(0, c, heads[c], "Muted", true);
        for (var i = 0; i < sessions.Count; i++)
        {
            var s = sessions[i];
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            Cell(i + 1, 0, s.Start.ToString("dd/MM HH:mm"));
            Cell(i + 1, 1, s.Rounds.ToString());
            Cell(i + 1, 2, s.AvgFps.ToString("0"), "Text", true);
            Cell(i + 1, 3, $"{s.PctUnder120:0} %");
            Cell(i + 1, 4, s.GpuMs.ToString("0.0"));
            Cell(i + 1, 5, $"{s.SystemCpu:0} %");
            Cell(i + 1, 6, $"{s.MemoryPct:0} %", s.MemoryPct >= 85 ? "Warn" : "Text");
        }
        return grid;
    }
}
