using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using ShanksitoTweaker.Core;
using ShanksitoTweaker.Ui;
using static ShanksitoTweaker.Ui.W;

namespace ShanksitoTweaker;

/// <summary>Window content: navigation and shared rows. Pages live in the Ui folder and are rebuilt from the latest scan.</summary>
public sealed partial class Shell : Grid
{
    public static bool Animate { get; set; } = true;

    public static readonly (string Key, string Label, string Icon, string Group)[] Pages =
    [
        ("home", "Tableau de bord", "\uE80F", ""),
        ("ai", "Shanksito AI", "\uE99A", ""),
        ("session", "Session de jeu", "\uE7FC", "Jeu"),
        ("valorant", "Réglages Valorant", "\uE790", "Jeu"),
        ("fortnite", "Réglages Fortnite", "\uE945", "Jeu"),
        ("perf", "Performances", "\uE9D9", "Jeu"),
        ("windows", "Windows", "\uE713", "Optimiser"),
        ("display", "Affichage", "\uE7F4", "Optimiser"),
        ("network", "Réseau et ping", "\uE839", "Optimiser"),
        ("startup", "Démarrage", "\uE7E8", "Alléger"),
        ("services", "Services", "\uE912", "Alléger"),
        ("tasks", "Tâches planifiées", "\uE823", "Alléger"),
        ("clean", "Nettoyage", "\uE74D", "Alléger"),
        ("health", "Santé du PC", "\uE95E", "Système"),
        ("undo", "Historique", "\uE81C", "Système"),
    ];

    private readonly AppState _state;
    private readonly ContentControl _host = new();
    private readonly TextBlock _status;
    private readonly ScrollViewer _scroll;
    private readonly Dictionary<string, RadioButton> _nav = [];
    private readonly TextBox _search = new() { Height = 38 };
    private string _current = "home";
    private DispatcherTimer? _monitor;
    private List<GpuSample>? _recording;
    private SolidColorBrush? _pulse;

    public Shell(AppState state)
    {
        _state = state;
        Background = B("Bg");
        TextElement.SetFontFamily(this, F("TextFont"));
        ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(240) });
        ColumnDefinitions.Add(new ColumnDefinition());
        RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        RowDefinitions.Add(new RowDefinition());
        RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

        // Sized to fit the 860 px window without a scrollbar; it only scrolls on smaller windows.
        var nav = new StackPanel { Margin = new Thickness(14, 18, 14, 10) };
        nav.Children.Add(Brand());
        var group = "";
        foreach (var (key, label, icon, section) in Pages)
        {
            if (section != group)
            {
                group = section;
                nav.Children.Add(Label(section, "Faint", 10.5).With(t => t.Margin = new Thickness(14, 14, 0, 4)));
            }
            var content = new StackPanel { Orientation = Orientation.Horizontal };
            // No explicit color: icon and label follow the entry's own state.
            content.Children.Add(new TextBlock { Text = icon, FontFamily = F("Icons"), FontSize = 15, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 12, 0) });
            content.Children.Add(new TextBlock { Text = label, VerticalAlignment = VerticalAlignment.Center });
            var button = new RadioButton { Content = content, GroupName = "nav", Style = (Style)Application.Current.Resources["Nav"] };
            button.Click += (_, _) =>
            {
                _search.Text = "";
                Show(key);
            };
            _nav[key] = button;
            nav.Children.Add(button);
        }
        var sidebar = new DockPanel();
        var footer = Footer();
        DockPanel.SetDock(footer, Dock.Bottom);
        sidebar.Children.Add(footer);
        sidebar.Children.Add(new ScrollViewer { Content = nav, VerticalScrollBarVisibility = ScrollBarVisibility.Auto });
        var side = new Border { Background = B("Side"), BorderBrush = B("Line"), BorderThickness = new Thickness(0, 0, 1, 0), Child = sidebar };
        SetRowSpan(side, 3);
        Children.Add(side);

        // Ambient light behind the content: two static gradients, drawn once.
        foreach (var glow in new[] { Glow("Accent", new Point(0.1, 0), 0x18, 0.8, 0.55), Glow("Info", new Point(1, 1), 0x0C, 0.7, 0.6) })
        {
            var layer = new Border { Background = glow, IsHitTestVisible = false };
            SetColumn(layer, 1);
            SetRowSpan(layer, 2);
            Children.Add(layer);
        }

        var searchBox = new Grid { Margin = new Thickness(32, 18, 28, 0), HorizontalAlignment = HorizontalAlignment.Left };
        _search.Width = 440;
        _search.Padding = new Thickness(36, 0, 10, 0);
        _search.ToolTip = "Rechercher un réglage";
        var hint = Text("Rechercher un réglage…", 13, "Faint").With(t =>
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
        searchBox.Children.Add(_search);
        searchBox.Children.Add(hint);
        searchBox.Children.Add(Icon("\uE721", 13).With(i =>
        {
            i.HorizontalAlignment = HorizontalAlignment.Left;
            i.Margin = new Thickness(13, 0, 0, 0);
            i.IsHitTestVisible = false;
        }));
        SetColumn(searchBox, 1);
        Children.Add(searchBox);

        _scroll = new ScrollViewer { Content = _host, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Padding = new Thickness(32, 20, 26, 30) };
        SetColumn(_scroll, 1);
        SetRow(_scroll, 1);
        Children.Add(_scroll);

        _status = Text(_state.Admin ? "Prêt. Chaque réglage est sauvegardé avant d'être changé." : "Sans droits admin : réglages système en lecture seule. Relance et accepte l'UAC.", 12, "Muted").With(t => t.VerticalAlignment = VerticalAlignment.Center);
        var dot = new Border { Width = 7, Height = 7, CornerRadius = new CornerRadius(3.5), Background = B(_state.Admin ? "Good" : "Warn"), Margin = new Thickness(0, 1, 10, 0), VerticalAlignment = VerticalAlignment.Center };
        var line = new StackPanel { Orientation = Orientation.Horizontal };
        line.Children.Add(dot);
        line.Children.Add(_status);
        var bar = new Border { Background = B("Side"), BorderBrush = B("Line"), BorderThickness = new Thickness(0, 1, 0, 0), Padding = new Thickness(32, 9, 20, 10), Child = line };
        SetColumn(bar, 1);
        SetRow(bar, 2);
        Children.Add(bar);
    }

    private static RadialGradientBrush Glow(string color, Point center, byte alpha, double radiusX, double radiusY)
    {
        var glow = new RadialGradientBrush { Center = center, GradientOrigin = center, RadiusX = radiusX, RadiusY = radiusY };
        glow.GradientStops.Add(new GradientStop(Tint(color, alpha).Color, 0));
        glow.GradientStops.Add(new GradientStop(Tint(color, 0).Color, 1));
        glow.Freeze();
        return glow;
    }

    private static UIElement Brand()
    {
        var mark = new Grid();
        mark.Children.Add(new Border { CornerRadius = new CornerRadius(11), Background = B("AccentGradient") });
        mark.Children.Add(new Border { CornerRadius = new CornerRadius(11), BorderThickness = new Thickness(1), BorderBrush = B("SheenEdge") });
        mark.Children.Add(Icon("\uEB42", 17).With(i =>
        {
            i.Foreground = Brushes.White;
            i.HorizontalAlignment = HorizontalAlignment.Center;
        }));
        var logo = new Border { Width = 36, Height = 36, Margin = new Thickness(0, 0, 12, 0), Child = mark };
        var names = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        names.Children.Add(Display("Shanksito", 21).With(t => t.Margin = new Thickness(0, 0, 0, -1)));
        names.Children.Add(Label("Tweaker · Valorant · Fortnite", "Faint", 10));
        var row = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(8, 0, 0, 10) };
        row.Children.Add(logo);
        row.Children.Add(names);
        return row;
    }

    private UIElement Footer()
    {
        var stack = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        stack.Children.Add(Text(_state.Admin ? "Accès complet" : "Lecture seule", 12.5, "Text", true));
        stack.Children.Add(Label($"Version {Installer.Version}", "Faint", 10));
        var row = new DockPanel();
        var shield = Badge(_state.Admin ? "\uE7EF" : "\uE7BA", _state.Admin ? "Good" : "Warn", 30).With(b => b.Margin = new Thickness(0, 0, 10, 0));
        row.ToolTip = _state.Admin ? "Droits admin : tous les réglages sont disponibles" : "Sans droits admin : relance et accepte l'UAC";
        row.Children.Add(shield);
        row.Children.Add(stack);
        return new Border
        {
            Margin = new Thickness(14, 4, 14, 12), Padding = new Thickness(10, 8, 10, 8), CornerRadius = new CornerRadius(12),
            Background = B("Panel"), BorderBrush = B("Line"), BorderThickness = new Thickness(1), Child = row,
        };
    }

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

    public void Show(string key)
    {
        // Only a new page, or one replacing the loading skeleton, plays its entrance:
        // a refresh of the page in view (a reply, a change applied) must not jump.
        var entrance = key != _current || _pulse is not null || _host.Content is null;
        StopMonitor();
        _current = key;
        _nav[key].IsChecked = true;
        var page = key switch
        {
            "home" => HomePage(),
            "ai" => AiPage(),
            "session" => SessionPage(),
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
            _ => UndoPage(),
        };
        _host.Content = page;
        _scroll.ScrollToTop();
        if (entrance) Reveal(page);
    }

    /// <summary>The first blocks of a page rise in one after the other; the rest, below the fold, just appear.</summary>
    private static void Reveal(UIElement page)
    {
        if (!Motion.Enabled) return;
        if (page is not Panel panel)
        {
            Motion.Enter(page);
            return;
        }
        var i = 0;
        foreach (UIElement child in panel.Children)
        {
            if (i == 9) break;
            Motion.Enter(child, i * 30, 14);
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
            gain.Children.Add(Icon("\uE9D2", 12, "Info").With(i => i.Margin = new Thickness(0, 0, 7, 0)));
            gain.Children.Add(Text(tweak.Gain, 12, "Info", true));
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
