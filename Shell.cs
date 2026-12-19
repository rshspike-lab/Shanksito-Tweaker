using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;
using System.Windows.Threading;
using ShanksitoTweaker.Core;
using ShanksitoTweaker.Ui;
using static ShanksitoTweaker.Ui.W;

namespace ShanksitoTweaker;

/// <summary>
/// Window content. Navigation sits on top: five sections, then the pages of the chosen section as pills.
/// Pages live in the Ui folder and are rebuilt from the latest scan.
/// </summary>
public sealed partial class Shell : Grid
{
    public static bool Animate { get; set; } = true;

    public static readonly (string Key, string Label, string Icon)[] Sections =
    [
        ("Accueil", "Accueil", "home"),
        ("Jeu", "Jeu", "device-gamepad-2"),
        ("Optimiser", "Optimiser", "rocket"),
        ("Alléger", "Alléger", "brush"),
        ("Système", "Système", "heart-rate-monitor"),
    ];

    public static readonly (string Key, string Label, string Icon, string Group)[] Pages =
    [
        ("home", "Tableau de bord", "layout-dashboard", "Accueil"),
        ("ai", "Shanksito AI", "sparkles", "Accueil"),
        ("session", "Session de jeu", "player-play", "Jeu"),
        ("games", "Mes jeux", "device-gamepad-2", "Jeu"),
        ("perf", "Performances", "chart-line", "Jeu"),
        ("windows", "Windows", "brand-windows", "Optimiser"),
        ("display", "Affichage", "device-desktop", "Optimiser"),
        ("network", "Réseau et ping", "network", "Optimiser"),
        ("startup", "Démarrage", "power", "Alléger"),
        ("services", "Services", "server-cog", "Alléger"),
        ("tasks", "Tâches planifiées", "calendar-time", "Alléger"),
        ("clean", "Nettoyage", "trash", "Alléger"),
        ("health", "Santé du PC", "heart-rate-monitor", "Système"),
        ("undo", "Historique", "history", "Système"),
    ];

    /// <summary>One page per game, opened from "Mes jeux", which stays lit in the navigation for them.</summary>
    public static readonly (string Key, string Label, string Icon)[] GamePages =
    [
        ("valorant", "Valorant", "target"),
        ("fortnite", "Fortnite", "bolt"),
        ("minecraft", "Minecraft", "box"),
        ("roblox", "Roblox", "cube"),
        ("lol", "League of Legends", "trophy"),
        ("cs2", "Counter-Strike 2", "target"),
        ("rocketleague", "Rocket League", "rocket"),
        ("apex", "Apex Legends", "flame"),
        .. GameCatalog.Specs.Select(s => (s.Key, s.Label, GenreIcon(s.Genre))),
    ];

    public static string GenreIcon(Genre genre) => genre switch
    {
        Genre.Shooter => "target",
        Genre.Moba => "trophy",
        Genre.Racing => "gauge",
        Genre.OpenWorld => "world",
        Genre.Survival => "flame",
        _ => "device-gamepad",
    };

    public static IEnumerable<(string Key, string Label, string Icon)> AllPages =>
        Pages.Select(p => (p.Key, p.Label, p.Icon)).Concat(GamePages);

    private readonly AppState _state;
    private readonly ContentControl _host = new();
    private readonly TextBlock _status;
    private readonly ScrollViewer _scroll;
    private readonly Dictionary<string, RadioButton> _sections = [];
    private readonly Dictionary<string, RadioButton> _pills = [];
    private readonly Dictionary<string, string> _lastInSection = [];
    private readonly WrapPanel _subnav = new() { VerticalAlignment = VerticalAlignment.Center };
    private readonly TextBox _search = new() { Height = 38, Width = 200 };
    private readonly Storyboard? _ambient;
    private readonly Canvas _aurora;
    private string _current = "home";
    private string _section = "";
    private DispatcherTimer? _monitor;
    private List<GpuSample>? _recording;
    private SolidColorBrush? _pulse;

    public Shell(AppState state)
    {
        _state = state;
        Background = B("Bg");
        TextElement.SetFontFamily(this, F("TextFont"));
        RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        RowDefinitions.Add(new RowDefinition());
        RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

        var (aurora, ambient) = Aurora();
        _ambient = ambient;
        _aurora = aurora;
        SetRowSpan(aurora, 4);
        Children.Add(aurora);
        var grid = Backdrop();
        SetRowSpan(grid, 4);
        Children.Add(grid);

        Children.Add(Header());

        var subnav = new Border { Padding = new Thickness(36, 14, 36, 6), Child = _subnav };
        SetRow(subnav, 1);
        Children.Add(subnav);

        _scroll = new ScrollViewer { Content = _host, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Padding = new Thickness(36, 12, 30, 30) };
        SetRow(_scroll, 2);
        Children.Add(_scroll);

        _status = Text(_state.Admin ? "Prêt. Chaque réglage est sauvegardé avant d'être changé." : "Sans droits admin : réglages système en lecture seule. Relance et accepte l'UAC.", 12, "Muted").With(t => t.VerticalAlignment = VerticalAlignment.Center);
        var dot = new Border { Width = 7, Height = 7, CornerRadius = new CornerRadius(3.5), Background = B(_state.Admin ? "Good" : "Warn"), Margin = new Thickness(0, 1, 10, 0), VerticalAlignment = VerticalAlignment.Center };
        var line = new DockPanel();
        var version = Label($"Shanksito Tweaker {Installer.Version} · {(_state.Admin ? "accès complet" : "lecture seule")}", "Faint", 10.5).With(t => t.VerticalAlignment = VerticalAlignment.Center);
        DockPanel.SetDock(version, Dock.Right);
        line.Children.Add(version);
        line.Children.Add(dot);
        line.Children.Add(_status);
        var bar = new Border { Background = Tint("Side", 0xD9), BorderBrush = B("Line"), BorderThickness = new Thickness(0, 1, 0, 0), Padding = new Thickness(36, 8, 24, 9), Child = line };
        SetRow(bar, 3);
        Children.Add(bar);
    }

    // ---------- chrome ----------

    /// <summary>Three slow neon clouds behind everything. One storyboard, paused whenever the window is not in front.</summary>
    private static (Canvas, Storyboard?) Aurora()
    {
        var canvas = new Canvas { IsHitTestVisible = false, ClipToBounds = true };
        var story = Motion.Enabled ? new Storyboard() : null;
        foreach (var (color, alpha, x, y, size, dx, dy, seconds) in new[]
        {
            ("Accent", (byte)0x34, -260.0, -330.0, 980.0, 320.0, 160.0, 26.0),
            ("Violet", (byte)0x2C, 640.0, -360.0, 1040.0, -260.0, 220.0, 31.0),
            ("Neon", (byte)0x1E, 160.0, 420.0, 1000.0, 300.0, -170.0, 28.0),
        })
        {
            var fill = new RadialGradientBrush(Tint(color, alpha).Color, Tint(color, 0).Color);
            fill.Freeze();
            var cloud = new Ellipse { Width = size, Height = size * 0.72, Fill = fill, RenderTransform = new TranslateTransform() };
            Canvas.SetLeft(cloud, x);
            Canvas.SetTop(cloud, y);
            canvas.Children.Add(cloud);
            if (story is null) continue;
            foreach (var (axis, distance) in new[] { ("X", dx), ("Y", dy) })
            {
                var drift = new DoubleAnimation(0, distance, TimeSpan.FromSeconds(seconds * (axis == "X" ? 1 : 0.8)))
                {
                    AutoReverse = true,
                    RepeatBehavior = RepeatBehavior.Forever,
                    EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut },
                };
                Storyboard.SetTarget(drift, cloud);
                Storyboard.SetTargetProperty(drift, new PropertyPath($"(UIElement.RenderTransform).(TranslateTransform.{axis})"));
                story.Children.Add(drift);
            }
        }
        if (story is not null)
        {
            // Drifting clouds need no more than 30 frames a second.
            Timeline.SetDesiredFrameRate(story, 30);
            story.Begin(canvas, true);
        }
        return (canvas, story);
    }

    /// <summary>Fine grid fading down the window, drawn once.</summary>
    private static Rectangle Backdrop()
    {
        var tile = new DrawingBrush
        {
            Drawing = new GeometryDrawing(null, new Pen(Tint("LineHi", 0x30), 1), new GeometryGroup
            {
                Children = { new LineGeometry(new Point(0, 0), new Point(56, 0)), new LineGeometry(new Point(0, 0), new Point(0, 56)) },
            }),
            TileMode = TileMode.Tile,
            Viewport = new Rect(0, 0, 56, 56),
            ViewportUnits = BrushMappingMode.Absolute,
            Viewbox = new Rect(0, 0, 56, 56),
            ViewboxUnits = BrushMappingMode.Absolute,
        };
        tile.Freeze();
        var fade = new LinearGradientBrush(Color.FromArgb(0xCC, 0, 0, 0), Color.FromArgb(0, 0, 0, 0), 90);
        fade.Freeze();
        return new Rectangle { Fill = tile, OpacityMask = fade, IsHitTestVisible = false };
    }

    /// <summary>Pauses the background motion while another window, a game for instance, is in front.</summary>
    public void SetAmbient(bool on)
    {
        if (_ambient is null) return;
        if (on) _ambient.Resume(_aurora);
        else _ambient.Pause(_aurora);
    }

    private UIElement Header()
    {
        var bar = new DockPanel { Height = 66, Margin = new Thickness(22, 0, 18, 0) };

        var brand = Brand();
        DockPanel.SetDock(brand, Dock.Left);
        bar.Children.Add(brand);

        var tools = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        var searchBox = new Grid { Margin = new Thickness(0, 0, 10, 0) };
        _search.Padding = new Thickness(36, 0, 10, 0);
        _search.ToolTip = "Rechercher un réglage";
        var hint = Text("Rechercher…", 13, "Faint").With(t =>
        {
            t.IsHitTestVisible = false;
            t.VerticalAlignment = VerticalAlignment.Center;
            t.Margin = new Thickness(37, 0, 0, 0);
        });
        _search.TextChanged += (_, _) =>
        {
            hint.Visibility = _search.Text.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
            if (_search.Text.Trim().Length >= 2) ShowSearch(_search.Text.Trim());
            else if (_search.Text.Length == 0 && _host.Content is not null && _state.Data.Windows.Count > 0) Show(_current);
        };
        // The field opens up while you type in it.
        _search.GotKeyboardFocus += (_, _) => Widen(true);
        _search.LostKeyboardFocus += (_, _) => Widen(_search.Text.Length > 0);
        searchBox.Children.Add(_search);
        searchBox.Children.Add(hint);
        searchBox.Children.Add(Icon("search", 16, "Muted").With(i =>
        {
            i.HorizontalAlignment = HorizontalAlignment.Left;
            i.Margin = new Thickness(13, 0, 0, 0);
            i.IsHitTestVisible = false;
        }));
        tools.Children.Add(searchBox);
        var ai = Btn("Shanksito AI", () => Show("ai"), true, "sparkles");
        ai.Margin = new Thickness(0, 0, 10, 0);
        ai.Padding = new Thickness(14, 8, 16, 8);
        tools.Children.Add(ai);
        var shield = Badge(_state.Admin ? "shield-check" : "alert-triangle", _state.Admin ? "Good" : "Warn", 34);
        shield.ToolTip = _state.Admin ? "Droits admin : tous les réglages sont disponibles" : "Sans droits admin : relance et accepte l'UAC";
        tools.Children.Add(shield);
        DockPanel.SetDock(tools, Dock.Right);
        bar.Children.Add(tools);

        var tabs = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center };
        foreach (var (key, label, icon) in Sections)
        {
            var content = new StackPanel { Orientation = Orientation.Horizontal };
            content.Children.Add(Icons.Create(icon, 18).With(i => i.Margin = new Thickness(0, 0, 9, 0)));
            content.Children.Add(new TextBlock { Text = label, VerticalAlignment = VerticalAlignment.Center });
            var tab = new RadioButton { Content = content, GroupName = "section", Style = (Style)Application.Current.Resources["TopTab"] };
            tab.Click += (_, _) =>
            {
                _search.Text = "";
                Show(_lastInSection.TryGetValue(key, out var page) ? page : Pages.First(p => p.Group == key).Key);
            };
            _sections[key] = tab;
            tabs.Children.Add(tab);
        }
        bar.Children.Add(tabs);

        var shell = new Grid();
        shell.Children.Add(new Border { Background = Tint("Side", 0xC8), BorderBrush = B("Line"), BorderThickness = new Thickness(0, 0, 0, 1) });
        shell.Children.Add(new Border { Height = 1, VerticalAlignment = VerticalAlignment.Bottom, Background = B("NeonGradient"), Opacity = 0.55 });
        shell.Children.Add(bar);
        return shell;
    }

    private void Widen(bool open)
    {
        var width = open ? 300.0 : 200.0;
        if (Motion.Enabled) _search.BeginAnimation(WidthProperty, new DoubleAnimation(width, Motion.Normal) { EasingFunction = Motion.Out });
        else _search.Width = width;
    }

    private static UIElement Brand()
    {
        var mark = new Grid();
        mark.Children.Add(new Border
        {
            CornerRadius = new CornerRadius(11),
            Background = B("AccentGradient"),
            Effect = new System.Windows.Media.Effects.DropShadowEffect { Color = C("Accent"), ShadowDepth = 0, BlurRadius = 18, Opacity = 0.6 },
        });
        mark.Children.Add(new Border { CornerRadius = new CornerRadius(11), BorderThickness = new Thickness(1), BorderBrush = B("SheenEdge") });
        mark.Children.Add(Icon("droplet", 20, Brushes.White).With(i => i.HorizontalAlignment = HorizontalAlignment.Center));
        var logo = new Border { Width = 38, Height = 38, Margin = new Thickness(0, 0, 12, 0), Child = mark };
        var names = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        names.Children.Add(Display("SHANKSITO", 19).With(t => t.Margin = new Thickness(0, 0, 0, -2)));
        names.Children.Add(Label($"Tweaker · {Games.SupportedCount} jeux", "Faint", 10));
        var row = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        row.Children.Add(logo);
        row.Children.Add(names);
        return row;
    }

    /// <summary>Lights the section of a page and lists that section's pages as pills.</summary>
    private void SelectNavigation(string key)
    {
        var navKey = Pages.Any(p => p.Key == key) ? key : "games";
        var section = Pages.First(p => p.Key == navKey).Group;
        _lastInSection[section] = key;
        _sections[section].IsChecked = true;
        if (section != _section)
        {
            _section = section;
            _subnav.Children.Clear();
            _pills.Clear();
            var i = 0;
            foreach (var (pageKey, label, icon, _) in Pages.Where(p => p.Group == section))
            {
                var content = new StackPanel { Orientation = Orientation.Horizontal };
                content.Children.Add(Icons.Create(icon, 16).With(ic => ic.Margin = new Thickness(0, 0, 8, 0)));
                content.Children.Add(new TextBlock { Text = label, VerticalAlignment = VerticalAlignment.Center });
                var pill = new RadioButton { Content = content, GroupName = "page", Style = (Style)Application.Current.Resources["SubTab"] };
                pill.Click += (_, _) =>
                {
                    _search.Text = "";
                    Show(pageKey);
                };
                _pills[pageKey] = pill;
                _subnav.Children.Add(pill);
                Motion.Enter(pill, i++ * 45, 10);
            }
        }
        if (_pills.TryGetValue(navKey, out var current)) current.IsChecked = true;
    }

    // ---------- pages ----------

    /// <summary>Skeleton of a page while the scan runs. Its single pulse animation stops with it.</summary>
    public void ShowLoading()
    {
        StopPulse();
        _pulse = new SolidColorBrush(C("Raised"));
        if (Motion.Enabled)
            _pulse.BeginAnimation(Brush.OpacityProperty, new DoubleAnimation(0.45, 1, TimeSpan.FromMilliseconds(750)) { AutoReverse = true, RepeatBehavior = RepeatBehavior.Forever });
        _host.Content = Skeleton(_pulse);
    }

    private void StopPulse()
    {
        // An endless animation left on a dropped brush would keep the render loop awake.
        _pulse?.BeginAnimation(Brush.OpacityProperty, null);
        _pulse = null;
    }

    public void StopMonitor()
    {
        _monitor?.Stop();
        _monitor = null;
        StopPulse();
    }

    private static int Order(string key)
    {
        var all = AllPages.Select(p => p.Key).ToList();
        return all.IndexOf(key);
    }

    public void Show(string key)
    {
        // Only a new page, or one replacing the loading skeleton, plays its entrance:
        // a refresh of the page in view (a reply, a change applied) must not jump.
        var entrance = key != _current || _pulse is not null || _host.Content is null;
        var direction = Math.Sign(Order(key) - Order(_current));
        StopMonitor();
        _current = key;
        SelectNavigation(key);
        var page = key switch
        {
            "home" => HomePage(),
            "ai" => AiPage(),
            "session" => SessionPage(),
            "games" => GamesPage(),
            "valorant" => ValorantPage(),
            "fortnite" => FortnitePage(),
            "perf" => PerfPage(),
            "windows" => WindowsPage(),
            "display" => DisplayPage(),
            "network" => NetworkPage(),
            "startup" => TweakListPage("Démarrage", "Interrupteur à droite : l'appli ne se lance plus avec Windows. Même mécanisme que le Gestionnaire des tâches. Rien n'est désinstallé.", _state.Data.Startup, "Couper les conseillés", "startup", true),
            "services" => TweakListPage("Services", "Passe des services tiers en démarrage manuel et les arrête. Defender, pare-feu et Vanguard ne sont jamais proposés.", _state.Data.Services, "Passer les conseillés en manuel", "services", false),
            "tasks" => TweakListPage("Tâches planifiées", "Tâches lancées toutes seules par les applis installées. Celles de Windows, du matériel, des pilotes, de Riot et d'Epic ne sont pas listées.", _state.Data.Tasks, "Couper les conseillées", "tasks", false),
            "clean" => CleanPage(),
            "health" => HealthPage(),
            "undo" => UndoPage(),
            _ => _state.Data.Library.FirstOrDefault(g => g.Key == key) is { } game ? GamePage(game) : HomePage(),
        };
        _host.Content = page;
        _scroll.ScrollToTop();
        if (entrance) Reveal(page, direction);
    }

    /// <summary>The page slides in from the side it comes from; its first blocks then rise one after the other.</summary>
    private void Reveal(UIElement page, int direction)
    {
        if (!Motion.Enabled) return;
        if (direction != 0)
        {
            var slide = new TranslateTransform(direction * 36, 0);
            _host.RenderTransform = slide;
            slide.BeginAnimation(TranslateTransform.XProperty, new DoubleAnimation(0, Motion.Normal) { EasingFunction = Motion.Out });
        }
        if (page is not Panel panel)
        {
            Motion.Enter(page);
            return;
        }
        var i = 0;
        foreach (UIElement child in panel.Children)
        {
            if (i == 9) break;
            Motion.Enter(child, i * 32, 16);
            i++;
        }
    }

    private void ShowSearch(string query)
    {
        StopMonitor();
        var page = W.Page("Recherche", $"Réglages contenant « {query} ».");
        var hits = _state.Data.AllTweaks
            .Where(t => t.Title.Contains(query, StringComparison.OrdinalIgnoreCase) || t.Why.Contains(query, StringComparison.OrdinalIgnoreCase))
            .Take(30).ToList();
        if (hits.Count == 0) page.Children.Add(Text("Aucun réglage trouvé.", 13, "Muted"));
        foreach (var tweak in hits) page.Children.Add(TweakRow(tweak));
        _host.Content = page;
        _scroll.ScrollToTop();
    }

    private void SetStatus(string message)
    {
        _status.Text = message;
        Motion.FadeIn(_status);
    }

    public void OnMatchFinished(MatchReport report)
    {
        _state.Data.Matches.Insert(0, report);
        SetStatus($"Partie terminée : {report.Verdict}");
        if (_current is "home" or "session") Show(_current);
    }

    private void Rescan(string page)
    {
        ShowLoading();
        Task.Run(_state.Scan).ContinueWith(_ => Dispatcher.Invoke(() => Show(page)));
    }

    private FrameworkElement TweakRow(Tweak tweak)
    {
        var applied = _state.IsApplied(tweak);
        var hasBackup = _state.Engine.CanRevert(tweak.Id);
        var locked = tweak is StartupTweak { Locked: true };
        var userScope = tweak is StartupTweak { ApprovedRoot: RegRoot.HKCU } or IniTweak
            || (tweak is RegistryTweak registry && registry.Edits.All(x => x.Root == RegRoot.HKCU));
        var needsAdmin = !_state.Admin && !userScope;

        var toggle = Switch(applied);
        // Already in that state without a snapshot: there is no original value to go back to.
        toggle.IsEnabled = !locked && !needsAdmin && (!applied || hasBackup);
        toggle.Click += async (_, _) =>
        {
            toggle.IsEnabled = false;
            var turnOn = toggle.IsChecked == true;
            var (result, now) = await Task.Run(() =>
            {
                var r = turnOn ? _state.Engine.Apply(tweak) : _state.Engine.Revert(tweak.Id);
                if (!turnOn && r.Ok && tweak is ScheduledTaskTweak task) task.Disabled = false;
                return (r, _state.Refresh(tweak));
            });
            SetStatus(result.Message);
            toggle.IsChecked = now;
            toggle.IsEnabled = !now || _state.Engine.CanRevert(tweak.Id);
        };
        DockPanel.SetDock(toggle, Dock.Right);

        var row = new DockPanel();
        row.Children.Add(toggle);
        var stack = new StackPanel { Margin = new Thickness(0, 0, 18, 0) };
        var title = new WrapPanel();
        title.Children.Add(Text(tweak.Title, 14.5, "Text", true).With(t => t.Margin = new Thickness(0, 0, 2, 0)));
        if (tweak.Recommended) title.Children.Add(Pill("conseillé", "Good"));
        if (tweak.Risk != Risk.Sur) title.Children.Add(Pill("à tester", "Warn"));
        if (tweak.Reboot) title.Children.Add(Pill("redémarrage", "Info"));
        if (applied && !hasBackup) title.Children.Add(Pill(tweak is StartupTweak or ScheduledTaskTweak ? "déjà coupé" : "déjà actif", "Muted"));
        stack.Children.Add(title);
        stack.Children.Add(Text(tweak.Why, 12.5, "Muted").With(t =>
        {
            t.Margin = new Thickness(0, 4, 0, 0);
            t.LineHeight = 18;
            t.TextTrimming = TextTrimming.CharacterEllipsis;
            t.MaxHeight = 54;
            t.ToolTip = tweak.Why;
        }));
        if (tweak.Gain.Length > 0 && tweak is not StartupTweak)
        {
            var gain = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 7, 0, 0) };
            gain.Children.Add(Icon("trending-up", 14, "Neon").With(i => i.Margin = new Thickness(0, 0, 7, 0)));
            gain.Children.Add(Text(tweak.Gain, 12, "Neon", true));
            stack.Children.Add(gain);
        }
        row.Children.Add(stack);
        return Card(row);
    }

    private async void ApplyAll(IEnumerable<Tweak> tweaks, string reloadPage, bool onlyRecommended = true)
    {
        var todo = tweaks.Where(t => (!onlyRecommended || t.Recommended) && !_state.IsApplied(t)).ToList();
        if (todo.Count == 0)
        {
            SetStatus("Rien à appliquer.");
            return;
        }
        var summary = string.Join("\n", todo.Take(25).Select(t => "• " + t.Title));
        if (MessageBox.Show($"Appliquer {todo.Count} réglages ?\n\n{summary}\n\nTous sauvegardés, annulables dans l'onglet Historique.", "Shanksito Tweaker", MessageBoxButton.YesNo) != MessageBoxResult.Yes)
            return;
        SetStatus($"Application de {todo.Count} réglages…");
        var results = await Task.Run(() => todo.Select(t =>
        {
            var result = _state.Engine.Apply(t);
            _state.Refresh(t);
            return result;
        }).ToList());
        var failed = results.Where(r => !r.Ok).ToList();
        Show(reloadPage);
        SetStatus(failed.Count == 0 ? $"{results.Count} réglages appliqués." : $"{results.Count - failed.Count} appliqués, {failed[0].Message}{(failed.Count > 1 ? $" (+{failed.Count - 1} autres échecs)" : "")}");
    }
}
