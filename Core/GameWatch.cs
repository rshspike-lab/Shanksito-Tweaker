using System.Diagnostics;
using System.Net.NetworkInformation;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace ShanksitoTweaker.Core;

public sealed class MatchSample
{
    public double Temp { get; set; }
    public double Util { get; set; }
    public double Clock { get; set; }
    public double Power { get; set; }
    public ulong Throttle { get; set; }
}

public sealed class MatchReport
{
    /// <summary>Reports saved by 1.0 have no game: they were all Valorant.</summary>
    public string Game { get; set; } = "Valorant";
    public DateTime Start { get; set; }
    public double Minutes { get; set; }
    public double AvgTemp { get; set; }
    public double MaxTemp { get; set; }
    public double AvgUtil { get; set; }
    public double AvgClock { get; set; }
    public double AvgPower { get; set; }
    public double ThermalPct { get; set; }
    public double PingAvg { get; set; }
    public double PingMax { get; set; }
    public double LossPct { get; set; }
    public int Spikes { get; set; }
    public string Verdict { get; set; } = "";
}

/// <summary>While a game runs: GPU and ping samples from outside. It only looks up process names, never opens the game.</summary>
public sealed class GameWatcher(ISystemApi sys, Action<MatchReport> finished) : IDisposable
{
    private readonly CancellationTokenSource _stop = new();
    private readonly List<MatchSample> _gpu = [];
    private readonly List<double> _pings = [];
    private DateTime _started;
    private string? _game;

    public string[] ProcessNames { get; init; } = Games.Watched.Select(g => g.Process).Distinct().ToArray();
    public int PollSeconds { get; init; } = 5;
    public double MinMinutes { get; init; } = 1;
    public Action? GameStarted { get; init; }

    public static string Folder => Path.Combine(BackupStore.DefaultDir, "matches");

    /// <summary>Any supported game.</summary>
    public static bool GameRunning() => Running(Games.Watched.Select(g => g.Process).Distinct()) is not null;

    public static bool GameRunning(string label) =>
        Running(Games.Watched.Where(g => g.Label == label).Select(g => g.Process).Distinct()) is not null;

    public static string Label(string process) =>
        Games.Watched.FirstOrDefault(g => g.Process.Equals(process, StringComparison.OrdinalIgnoreCase))?.Label ?? process;

    /// <summary>A shared exe such as javaw only counts when its window title names the game.</summary>
    public static bool Matches(string process, string windowTitle)
    {
        var rule = Games.Watched.FirstOrDefault(g => g.Process.Equals(process, StringComparison.OrdinalIgnoreCase));
        return rule?.Title is not { } title || Regex.IsMatch(windowTitle, title, RegexOptions.IgnoreCase);
    }

    private static string? Running(IEnumerable<string> names)
    {
        foreach (var name in names)
        {
            var found = Process.GetProcessesByName(name);
            var hit = false;
            foreach (var p in found)
            {
                using (p)
                {
                    if (hit) continue;
                    try
                    {
                        hit = Matches(name, p.MainWindowTitle);
                    }
                    catch (InvalidOperationException)
                    {
                        // Exited between the listing and the read.
                    }
                }
            }
            if (hit) return name;
        }
        return null;
    }

    public void Start() => Task.Run(Loop);

    public void Dispose() => _stop.Cancel();

    private async Task Loop()
    {
        using var ping = new Ping();
        var tick = 0;
        while (!_stop.IsCancellationRequested)
        {
            try
            {
                await Task.Delay(1000, _stop.Token);
            }
            catch (OperationCanceledException)
            {
                break;
            }
            tick++;
            try
            {
                Step(tick, ping);
            }
            catch (Exception ex)
            {
                // One bad sample must not end the watch for the rest of the game.
                Journal.Add($"SURVEILLANCE {ex.GetType().Name}: {ex.Message}");
            }
        }
        // Closing the app mid-game still keeps what was measured so far.
        if (_game is not null) Finish(false);
    }

    private void Step(int tick, Ping ping)
    {
        if (tick % PollSeconds == 0)
        {
            var running = Running(_game is null ? ProcessNames : [_game]);
            if (running is not null && _game is null)
            {
                _game = running;
                _started = DateTime.Now;
                _gpu.Clear();
                _pings.Clear();
                Journal.Add($"SURVEILLANCE partie détectée ({Label(running)})");
                GameStarted?.Invoke();
            }
            else if (running is null && _game is not null)
            {
                Finish(true);
            }
            if (_game is not null && Gpu.Sample(sys) is { } s)
                _gpu.Add(new MatchSample { Temp = s.Temp, Util = s.Util, Clock = s.Clock, Power = s.Power, Throttle = s.Throttle });
        }
        if (_game is not null) _pings.Add(PingOnce(ping));
    }

    private void Finish(bool notify)
    {
        var game = _game!;
        _game = null;
        var report = Summarize(_started, _gpu, _pings);
        report.Game = Label(game);
        if (report.Minutes < MinMinutes) return;
        Save(report);
        if (notify) finished(report);
    }

    private static double PingOnce(Ping ping)
    {
        try
        {
            var reply = ping.Send("1.1.1.1", 800);
            return reply.Status == IPStatus.Success ? reply.RoundtripTime : -1;
        }
        catch (PingException)
        {
            return -1;
        }
    }

    public static MatchReport Summarize(DateTime start, List<MatchSample> gpu, List<double> pings)
    {
        var report = new MatchReport { Start = start, Minutes = (DateTime.Now - start).TotalMinutes };
        // Menus between rounds barely load the GPU and would hide what happens in play.
        var busy = gpu.Where(s => s.Util >= 30).ToList();
        if (busy.Count > 0)
        {
            report.AvgTemp = busy.Average(s => s.Temp);
            report.MaxTemp = busy.Max(s => s.Temp);
            report.AvgUtil = busy.Average(s => s.Util);
            report.AvgClock = busy.Average(s => s.Clock);
            report.AvgPower = busy.Average(s => s.Power);
            report.ThermalPct = 100.0 * busy.Count(s => (s.Throttle & 0x68) != 0) / busy.Count;
        }
        var good = pings.Where(p => p >= 0).ToList();
        if (pings.Count > 0) report.LossPct = 100.0 * (pings.Count - good.Count) / pings.Count;
        if (good.Count > 0)
        {
            var ordered = good.Order().ToList();
            var median = ordered[ordered.Count / 2];
            report.PingAvg = good.Average();
            report.PingMax = good.Max();
            report.Spikes = good.Count(p => p > median + 30);
        }
        report.Verdict = Judge(report);
        return report;
    }

    public static string Judge(MatchReport r)
    {
        if (r.ThermalPct >= 10 || r.MaxTemp >= 87) return $"Chaleur : le GPU a touché {r.MaxTemp:0} °C. C'est le refroidissement qui limite.";
        if (r.LossPct >= 2 || r.Spikes >= 5) return $"Réseau instable : {r.Spikes} pics de ping et {r.LossPct:0.#} % de perte pendant la partie.";
        if (r.AvgUtil >= 92) return "GPU à fond : baisse encore les graphismes pour gagner des FPS.";
        if (r.AvgUtil is > 0 and < 75) return "GPU pas saturé : si les FPS sont sous ta limite, c'est le CPU ou l'arrière-plan.";
        return "Partie saine : rien d'anormal côté GPU et réseau.";
    }

    public static void Save(MatchReport report)
    {
        Directory.CreateDirectory(Folder);
        File.WriteAllText(Path.Combine(Folder, $"{report.Start:yyyyMMdd-HHmmss}.json"), JsonSerializer.Serialize(report));
    }

    public static List<MatchReport> LoadAll()
    {
        if (!Directory.Exists(Folder)) return [];
        var list = new List<MatchReport>();
        foreach (var file in Directory.GetFiles(Folder, "*.json"))
        {
            try
            {
                if (JsonSerializer.Deserialize<MatchReport>(File.ReadAllText(file)) is { } report) list.Add(report);
            }
            catch (JsonException)
            {
                // A damaged report is simply skipped.
            }
        }
        return list.OrderByDescending(r => r.Start).ToList();
    }
}
