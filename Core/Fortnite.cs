using System.Diagnostics;
using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace ShanksitoTweaker.Core;

public sealed class FortniteConfig
{
    public bool Found { get; set; }
    public string File { get; set; } = "";
    public DateTime SavedAt { get; set; }
    public double? FrameRateLimit { get; set; }
    public bool? VSync { get; set; }
    /// <summary>0 plein écran, 1 fenêtré plein écran, 2 fenêtré.</summary>
    public int? FullscreenMode { get; set; }
    public string Resolution { get; set; } = "";
    public string Rhi { get; set; } = "";
    public string FeatureLevel { get; set; } = "";

    /// <summary>The game's "Performance" rendering mode is stored as DirectX 11 with the mobile feature level.</summary>
    public bool PerformanceMode =>
        Rhi.Equals("dx11", StringComparison.OrdinalIgnoreCase) && FeatureLevel.Equals("es31", StringComparison.OrdinalIgnoreCase);

    public string RenderLabel => PerformanceMode ? "Performance" : Rhi.Length == 0 ? "inconnu" : Rhi.ToUpperInvariant().Replace("DX", "DirectX ");
}

/// <summary>Fortnite keeps its video settings in a local file, unlike Valorant: they can be changed here, game closed.</summary>
public static class FortniteFiles
{
    public const string ProcessName = "FortniteClient-Win64-Shipping";
    public const string MainSection = "/Script/FortniteGame.FortGameUserSettings";
    public const string Scalability = "ScalabilityGroups";
    public const string RhiSection = "D3DRHIPreference";
    public const string LaunchUri = "com.epicgames.launcher://apps/fn%3A4fe75bbc5a674f4f9b356b5c90567da5%3AFortnite?action=launch&silent=true";

    private const string ExeRelative = @"FortniteGame\Binaries\Win64\FortniteClient-Win64-Shipping.exe";
    private const string Manifests = @"C:\ProgramData\Epic\EpicGamesLauncher\Data\Manifests";
    private const string LauncherInstalled = @"C:\ProgramData\Epic\UnrealEngineLauncher\LauncherInstalled.dat";

    public static string ConfigFile => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "FortniteGame", "Saved", "Config", "WindowsClient", "GameUserSettings.ini");

    public static bool Running()
    {
        var found = Process.GetProcessesByName(ProcessName);
        foreach (var p in found) p.Dispose();
        return found.Length > 0;
    }

    public static string? GameExe() => GameExe(Manifests, LauncherInstalled);

    /// <summary>Epic's own install records first, then the usual folders.</summary>
    public static string? GameExe(string manifestDir, string launcherFile)
    {
        foreach (var folder in InstallFolders(manifestDir, launcherFile))
        {
            var exe = Path.Combine(folder, ExeRelative);
            if (System.IO.File.Exists(exe)) return exe;
        }
        return null;
    }

    private static IEnumerable<string> InstallFolders(string manifestDir, string launcherFile)
    {
        if (Directory.Exists(manifestDir))
        {
            foreach (var item in Directory.GetFiles(manifestDir, "*.item"))
            {
                if (ReadFortnite(item, root => [root]) is { } folder) yield return folder;
            }
        }
        if (System.IO.File.Exists(launcherFile)
            && ReadFortnite(launcherFile, root => root.TryGetProperty("InstallationList", out var list) && list.ValueKind == JsonValueKind.Array ? list.EnumerateArray() : []) is { } installed)
            yield return installed;
        foreach (var drive in new[] { "C", "D", "E" })
        {
            yield return $@"{drive}:\Program Files\Epic Games\Fortnite";
            yield return $@"{drive}:\Epic Games\Fortnite";
        }
    }

    private static string? ReadFortnite(string file, Func<JsonElement, IEnumerable<JsonElement>> entries)
    {
        try
        {
            using var doc = JsonDocument.Parse(System.IO.File.ReadAllText(file));
            foreach (var entry in entries(doc.RootElement))
            {
                if (entry.ValueKind != JsonValueKind.Object) continue;
                if (!entry.TryGetProperty("AppName", out var app) || app.GetString() != "Fortnite") continue;
                if (entry.TryGetProperty("InstallLocation", out var location) && location.GetString() is { Length: > 0 } path) return path;
            }
        }
        catch (Exception ex) when (ex is JsonException or IOException or UnauthorizedAccessException or InvalidOperationException)
        {
            // A damaged or foreign file is simply skipped.
        }
        return null;
    }

    public static FortniteConfig Load() => Load(ConfigFile);

    public static FortniteConfig Load(string file)
    {
        var config = new FortniteConfig { File = file };
        if (!System.IO.File.Exists(file)) return config;
        var text = Ini.Read(file).Text;
        config.Found = true;
        config.SavedAt = System.IO.File.GetLastWriteTime(file);
        string? Main(string key) => Ini.Get(text, MainSection, key);
        if (Ini.Number(Main("FrameRateLimit")) is { } cap) config.FrameRateLimit = cap;
        config.VSync = Ini.Bool(Main("bUseVSync"));
        if (int.TryParse(Main("PreferredFullscreenMode"), out var mode)) config.FullscreenMode = mode;
        if (Main("ResolutionSizeX") is { } x && Main("ResolutionSizeY") is { } y) config.Resolution = $"{x}x{y}";
        config.Rhi = Ini.Get(text, RhiSection, "PreferredRHI") ?? "";
        config.FeatureLevel = Ini.Get(text, RhiSection, "PreferredFeatureLevel") ?? "";
        return config;
    }
}

/// <summary>Minimal line-based INI editing: every other line, comment and the file encoding stay as they were.</summary>
public static class Ini
{
    public static (string Text, Encoding Encoding) Read(string file)
    {
        var bytes = System.IO.File.ReadAllBytes(file);
        if (bytes is [0xFF, 0xFE, ..]) return (Encoding.Unicode.GetString(bytes, 2, bytes.Length - 2), Encoding.Unicode);
        if (bytes is [0xEF, 0xBB, 0xBF, ..]) return (Encoding.UTF8.GetString(bytes, 3, bytes.Length - 3), new UTF8Encoding(true));
        return (Encoding.UTF8.GetString(bytes), new UTF8Encoding(false));
    }

    public static void Write(string file, string text, Encoding encoding)
    {
        var tmp = $"{file}.{Guid.NewGuid():N}.tmp";
        System.IO.File.WriteAllBytes(tmp, [.. encoding.GetPreamble(), .. encoding.GetBytes(text)]);
        System.IO.File.Move(tmp, file, true);
    }

    private static bool IsHeader(string line, out string name)
    {
        var t = line.Trim();
        name = t.Length >= 2 && t[0] == '[' && t[^1] == ']' ? t[1..^1] : "";
        return name.Length > 0;
    }

    private static bool IsKey(string line, string key)
    {
        var t = line.TrimStart();
        return t.Length > key.Length && t[key.Length] == '=' && t.StartsWith(key, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>Line range of the first section with that name: header index, then the index after its last line.</summary>
    private static (int Header, int End)? Section(string[] lines, string section)
    {
        for (var i = 0; i < lines.Length; i++)
        {
            if (!IsHeader(lines[i], out var name) || !name.Equals(section, StringComparison.OrdinalIgnoreCase)) continue;
            var end = i + 1;
            while (end < lines.Length && !IsHeader(lines[end], out _)) end++;
            return (i, end);
        }
        return null;
    }

    private static string NewLine(string text) => text.Contains("\r\n") ? "\r\n" : "\n";

    public static string? Get(string text, string section, string key)
    {
        var lines = Regex.Split(text, "\r?\n");
        if (Section(lines, section) is not { } range) return null;
        for (var i = range.Header + 1; i < range.End; i++)
            if (IsKey(lines[i], key)) return lines[i][(lines[i].IndexOf('=') + 1)..].Trim();
        return null;
    }

    public static string Set(string text, string section, string key, string value)
    {
        var nl = NewLine(text);
        var lines = Regex.Split(text, "\r?\n").ToList();
        if (Section(lines.ToArray(), section) is not { } range)
        {
            var end = text.Length == 0 || text.EndsWith('\n') ? "" : nl;
            return text + end + $"[{section}]{nl}{key}={value}{nl}";
        }
        for (var i = range.Header + 1; i < range.End; i++)
        {
            if (!IsKey(lines[i], key)) continue;
            lines[i] = $"{key}={value}";
            return string.Join(nl, lines);
        }
        // After the section's last real line, before the blank lines that separate it from the next one.
        var at = range.End;
        while (at > range.Header + 1 && lines[at - 1].Trim().Length == 0) at--;
        lines.Insert(at, $"{key}={value}");
        return string.Join(nl, lines);
    }

    public static string Remove(string text, string section, string key)
    {
        var lines = Regex.Split(text, "\r?\n").ToList();
        if (Section(lines.ToArray(), section) is not { } range) return text;
        for (var i = range.Header + 1; i < range.End; i++)
        {
            if (!IsKey(lines[i], key)) continue;
            lines.RemoveAt(i);
            return string.Join(NewLine(text), lines);
        }
        return text;
    }

    public static double? Number(string? value) =>
        double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out var n) ? n : null;

    public static bool? Bool(string? value) =>
        value is null ? null : value.Equals("True", StringComparison.OrdinalIgnoreCase);

    /// <summary>"240.000000" and "240" are the same value for the game.</summary>
    public static bool Same(string? current, string wanted) =>
        current is not null && (Number(current) is { } a && Number(wanted) is { } b
            ? Math.Abs(a - b) < 1e-6
            : current.Equals(wanted, StringComparison.OrdinalIgnoreCase));
}

public sealed record IniEdit(string Section, string Key, string Value);

public sealed class IniSnap
{
    public string Section { get; set; } = "";
    public string Key { get; set; } = "";
    public bool Exists { get; set; }
    public string Value { get; set; } = "";
}

/// <summary>Some keys of a game's settings file. Refused while the game runs: it rewrites the file when it quits.</summary>
public sealed class IniTweak : Tweak
{
    public string File { get; init; } = "";
    /// <summary>Process names that hold the file, separated by '|'.</summary>
    public string GameProcess { get; init; } = FortniteFiles.ProcessName;
    public SettingsFormat Format { get; init; } = SettingsFormat.Ini;
    public IReadOnlyList<IniEdit> Edits { get; init; } = [];

    public override bool IsApplied(ISystemApi s)
    {
        if (!System.IO.File.Exists(File)) return false;
        var text = Ini.Read(File).Text;
        return Edits.All(e => Ini.Same(SettingsText.Get(Format, text, e.Section, e.Key), e.Value));
    }

    public override Snapshot Capture(ISystemApi s)
    {
        // Checked before the snapshot is saved, so a refusal leaves nothing to undo.
        Guard(File, GameProcess);
        var text = Ini.Read(File).Text;
        return new Snapshot
        {
            Id = Id, Title = Title, When = DateTime.Now, IniPath = File, IniProcess = GameProcess, IniFormat = Format.ToString(),
            Ini = Edits.Select(e => SettingsText.Get(Format, text, e.Section, e.Key) is { } old
                ? new IniSnap { Section = e.Section, Key = e.Key, Exists = true, Value = old }
                : new IniSnap { Section = e.Section, Key = e.Key }).ToList(),
        };
    }

    public override void Apply(ISystemApi s, Snapshot snap)
    {
        Guard(File, GameProcess);
        var (text, encoding) = Ini.Read(File);
        foreach (var e in Edits) text = SettingsText.Set(Format, text, e.Section, e.Key, e.Value);
        Ini.Write(File, text, encoding);
    }

    public static void Restore(Snapshot snap)
    {
        Guard(snap.IniPath!, snap.IniProcess);
        var format = Enum.TryParse<SettingsFormat>(snap.IniFormat, out var f) ? f : SettingsFormat.Ini;
        var (text, encoding) = Ini.Read(snap.IniPath!);
        foreach (var e in snap.Ini)
            text = e.Exists ? SettingsText.Set(format, text, e.Section, e.Key, e.Value) : SettingsText.Remove(format, text, e.Section, e.Key);
        Ini.Write(snap.IniPath!, text, encoding);
    }

    private static void Guard(string file, string processes)
    {
        foreach (var process in processes.Split('|', StringSplitOptions.RemoveEmptyEntries))
        {
            var running = Process.GetProcessesByName(process);
            foreach (var p in running) p.Dispose();
            if (running.Length > 0) throw new InvalidOperationException("ferme le jeu d'abord, il réécrit ce fichier en quittant");
        }
        if (!System.IO.File.Exists(file)) throw new InvalidOperationException("fichier de réglages introuvable, lance le jeu une fois");
        // A read-only file is a choice the player made to lock the settings: it is left alone.
        if (new FileInfo(file).IsReadOnly) throw new InvalidOperationException("fichier en lecture seule, retire cet attribut pour le modifier");
    }
}
