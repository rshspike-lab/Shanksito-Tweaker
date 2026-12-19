using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using ShanksitoTweaker.Core;
using ShanksitoTweaker.Ui;
using static ShanksitoTweaker.Ui.W;

namespace ShanksitoTweaker;

public sealed partial class Shell
{
    private UIElement HomePage()
    {
        var d = _state.Data;
        var page = W.Page("Tableau de bord", "Ta configuration, tes dernières mesures et la suite à faire.");

        var chips = new WrapPanel { Margin = new Thickness(0, -6, 0, 10) };
        if (d.Cpu.Length > 0) chips.Children.Add(Chip("\uE950", ShortCpu(d.Cpu)));
        if (d.GpuName.Length > 0) chips.Children.Add(Chip("\uEEA1", d.GpuName.Replace("NVIDIA ", "")));
        if (d.RamGb > 0) chips.Children.Add(Chip("\uE964", $"{d.RamGb:0} Go de RAM"));
        if (d.GameDisplay is { } display) chips.Children.Add(Chip("\uE7F4", $"{display.Width}x{display.Height} · {display.Max} Hz"));
        if (chips.Children.Count > 0) page.Children.Add(chips);

        var top = new Grid();
        top.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(232) });
        top.ColumnDefinitions.Add(new ColumnDefinition());
        var ring = new StackPanel { HorizontalAlignment = HorizontalAlignment.Center };
        ring.Children.Add(new ScoreRing(d.Score) { Width = 150, Height = 150 });
        ring.Children.Add(Label("Score de configuration").With(t =>
        {
            t.HorizontalAlignment = HorizontalAlignment.Center;
            t.Margin = new Thickness(0, 6, 0, 2);
        }));
        ring.Children.Add(Text(d.Score >= 80 ? "Bien réglé" : d.Score >= 55 ? "Quelques points à corriger" : "Plusieurs freins à lever", 12.5, "Muted")
            .With(t => t.HorizontalAlignment = HorizontalAlignment.Center));
        top.Children.Add(Card(ring).With(c =>
        {
            c.Margin = new Thickness(0, 0, 10, 10);
            c.Padding = new Thickness(14, 18, 14, 16);
        }));

        var tiles = new UniformGrid { Columns = 2 };
        var last = d.Sessions.LastOrDefault();
        tiles.Children.Add(Tile("FPS moyens en partie", last is null ? "n/a" : $"{last.AvgFps:0}", "Text", last is null ? "aucune partie Valorant mesurée" : $"le {last.Start:dd/MM à HH:mm}"));
        if (!d.Valo.Found && d.Fortnite.Found)
        {
            var fn = d.Fortnite.FrameRateLimit ?? 0;
            tiles.Children.Add(Tile("Limite Fortnite", fn > 0 ? $"{fn:0} FPS" : "Aucune", fn is > 0 and <= 144 ? "Accent" : "Good", $"rendu {d.Fortnite.RenderLabel}"));
        }
        else
        {
            var capped = d.Valo.LimitAlways == true;
            tiles.Children.Add(Tile("Limite Valorant", capped ? $"{d.Valo.MaxAlways:0} FPS" : "Aucune", capped && d.Valo.MaxAlways <= 144 ? "Accent" : "Good"));
        }
        var screen = d.GameDisplay;
        tiles.Children.Add(Tile("Écran de jeu", screen is null ? "n/a" : $"{screen.Current} / {screen.Max} Hz", screen is not null && screen.Current < screen.Max ? "Accent" : "Good"));
        tiles.Children.Add(Tile("Température GPU", d.Gpu is null ? "n/a" : $"{d.Gpu.Temp:0} °C", d.Gpu is { Temp: >= 70, Util: < 15 } ? "Warn" : "Good", d.Gpu is null ? null : $"charge {d.Gpu.Util:0} %"));
        Grid.SetColumn(tiles, 1);
        top.Children.Add(tiles);
        page.Children.Add(top);

        page.Children.Add(Toolbar(
            Btn("Session de jeu", () => Show("session"), true, "\uE768"),
            Btn("Appliquer tout le conseillé", () => ApplyAll(d.Windows.Concat(d.GameWindows).Concat(d.FortniteTweaks).Concat(d.Network).Concat(d.Services).Concat(d.Tasks).Concat(d.Startup), "home"), false, "\uE73E").With(b => b.IsEnabled = _state.Admin),
            Btn("Analyser", () => Rescan("home"), false, "\uE895"),
            Btn("Copier le rapport", CopyReport, false, "\uE8C8")).With(t => t.Margin = new Thickness(0, 4, 0, 10)));

        // Shortcuts to each installed game, by its logo.
        var mine = new List<(string Key, string Label)>();
        if (d.Valo.Found || ValorantFiles.GameExe() is not null) mine.Add(("valorant", "Valorant"));
        if (d.FortniteInstalled || d.Fortnite.Found) mine.Add(("fortnite", "Fortnite"));
        mine.AddRange(d.Library.Where(g => g.Installed).Select(g => (g.Key, g.Label)));
        if (mine.Count > 0)
        {
            page.Children.Add(Heading("Tes jeux"));
            var strip = new WrapPanel { Margin = new Thickness(0, 0, 0, 6) };
            foreach (var (key, label) in mine)
            {
                var go = Btn(label, () => Show(key));
                go.Content = Icons.LogoBox(key, label, 132, 30);
                go.Padding = new Thickness(18, 12, 18, 12);
                go.ToolTip = $"Optimiser {label}";
                strip.Children.Add(go);
            }
            page.Children.Add(strip);
        }

        if (d.Sessions.Count >= 2)
        {
            var sessions = d.Sessions.TakeLast(12).ToList();
            var chart = new StackPanel();
            chart.Children.Add(Label("FPS par session · Valorant").With(t => t.Margin = new Thickness(0, 0, 0, 8)));
            chart.Children.Add(new LineChart
            {
                Height = 150,
                Values = sessions.Select(s => s.AvgFps).ToList(),
                Labels = sessions.Select(s => s.Start.ToString("dd/MM")).ToList(),
                Marks = Journal.ChangedSessions(sessions, Journal.Read()),
            });
            page.Children.Add(Card(chart));
        }

        var todo = d.Findings.Count(f => f.Severity is Severity.Critique or Severity.Attention);
        page.Children.Add(Heading(todo == 0 ? "Rien d'urgent" : $"À faire maintenant · {todo}"));
        foreach (var finding in d.Findings) page.Children.Add(FindingCard(finding));
        return page;
    }

    /// <summary>"11th Gen Intel(R) Core(TM) i7-11800H @ 2.30GHz" becomes "Intel Core i7-11800H".</summary>
    private static string ShortCpu(string name)
    {
        var text = Regex.Replace(name, @"\((R|TM)\)|\s+@.*$|\s+\d+-Core Processor|\bCPU\b|^\d+(st|nd|rd|th) Gen\s+", "", RegexOptions.IgnoreCase);
        return Regex.Replace(text, @"\s{2,}", " ").Trim();
    }

    private Border FindingCard(Finding finding)
    {
        var (edge, glyph) = finding.Severity switch
        {
            Severity.Critique => ("Accent", "\uE783"),
            Severity.Attention => ("Warn", "\uE7BA"),
            Severity.Ok => ("Good", "\uE73E"),
            _ => ("Info", "\uE946"),
        };
        var row = new DockPanel();
        row.Children.Add(Badge(glyph, edge, 34).With(b => b.Margin = new Thickness(0, 0, 14, 0)));
        if (finding.ActionTarget is { } target)
        {
            var action = Btn(finding.ActionLabel!, () => Open(target));
            action.Margin = new Thickness(8, 0, 0, 0);
            action.VerticalAlignment = VerticalAlignment.Center;
            DockPanel.SetDock(action, Dock.Right);
            row.Children.Add(action);
        }
        if (finding.Page is { } pageKey)
        {
            var go = Ghost("Y aller", () => Show(pageKey));
            DockPanel.SetDock(go, Dock.Right);
            row.Children.Add(go);
        }
        row.Children.Add(Line(finding.Title, finding.Detail));
        return Card(row, finding.Severity == Severity.Info ? null : edge);
    }

    private void CopyReport()
    {
        Clipboard.SetText(_state.AdvisorReport());
        SetStatus("Rapport copié dans le presse-papiers.");
    }
}
