using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace ShanksitoTweaker.Core;

/// <summary>How a game writes its settings: INI sections, "key:value" lines (Minecraft), or Roblox's XML.</summary>
public enum SettingsFormat { Ini, Colon, RobloxXml }

public static class SettingsText
{
    private static Regex Xml(string key) => new($"<(?<tag>\\w+) name=\"{Regex.Escape(key)}\">(?<value>[^<]*)</\\k<tag>>");

    private static bool IsColonKey(string line, string key) =>
        line.Length > key.Length && line[key.Length] == ':' && line.StartsWith(key, StringComparison.Ordinal);

    private static string NewLine(string text) => text.Contains("\r\n") ? "\r\n" : "\n";

    public static string? Get(SettingsFormat format, string text, string section, string key)
    {
        switch (format)
        {
            case SettingsFormat.Colon:
                foreach (var line in Regex.Split(text, "\r?\n"))
                    if (IsColonKey(line, key)) return line[(key.Length + 1)..];
                return null;
            case SettingsFormat.RobloxXml:
                var match = Xml(key).Match(text);
                return match.Success ? match.Groups["value"].Value : null;
            default:
                return Ini.Get(text, section, key);
        }
    }

    public static string Set(SettingsFormat format, string text, string section, string key, string value)
    {
        switch (format)
        {
            case SettingsFormat.Colon:
            {
                var nl = NewLine(text);
                var lines = Regex.Split(text, "\r?\n").ToList();
                var at = lines.FindIndex(l => IsColonKey(l, key));
                if (at >= 0)
                {
                    lines[at] = $"{key}:{value}";
                    return string.Join(nl, lines);
                }
                var end = text.Length == 0 || text.EndsWith('\n') ? "" : nl;
                return text + end + $"{key}:{value}{nl}";
            }
            case SettingsFormat.RobloxXml:
            {
                var match = Xml(key).Match(text);
                // Roblox writes every setting it knows: a missing one is not ours to invent.
                if (!match.Success) throw new InvalidOperationException($"réglage {key} absent du fichier");
                var value0 = match.Groups["value"];
                return text[..value0.Index] + value + text[(value0.Index + value0.Length)..];
            }
            default:
                return Ini.Set(text, section, key, value);
        }
    }

    public static string Remove(SettingsFormat format, string text, string section, string key)
    {
        switch (format)
        {
            case SettingsFormat.Colon:
            {
                var lines = Regex.Split(text, "\r?\n").ToList();
                var at = lines.FindIndex(l => IsColonKey(l, key));
                if (at < 0) return text;
                lines.RemoveAt(at);
                return string.Join(NewLine(text), lines);
            }
            case SettingsFormat.RobloxXml:
                return text;
            default:
                return Ini.Remove(text, section, key);
        }
    }
}

public sealed record ChecklistItem(string Label, string Want);

public sealed record DetectedSetting(string Label, string Want, string? Seen, bool? Ok);

/// <summary>One supported game as found on this PC.</summary>
public sealed class GameInfo
{
    public string Key { get; init; } = "";
    public string Label { get; init; } = "";
    public string Icon { get; init; } = "";
    public string Intro { get; init; } = "";
    public string Platform { get; set; } = "";
    public bool Installed { get; set; }
    public List<string> Exes { get; } = [];
    /// <summary>Opened through Explorer, so the game starts unelevated.</summary>
    public string? Launch { get; set; }
    /// <summary>Launcher the game needs: left open by the game session.</summary>
    public string? KeepOpen { get; set; }
    /// <summary>Process names whose network traffic can be tagged; empty when the exe is shared (Java).</summary>
    public bool Qos { get; init; } = true;
    public Genre Genre { get; init; } = Genre.Casual;
    /// <summary>Offered a high CPU priority. Off for games whose anti-cheat watches process settings closely.</summary>
    public bool CpuPriority { get; init; } = true;
    public string? SettingsFile { get; set; }
    public List<DetectedSetting> Detected { get; } = [];
    public List<Tweak> FileTweaks { get; } = [];
    public List<ChecklistItem> InGame { get; } = [];
    public List<ChecklistItem> Advice { get; } = [];
}

public sealed record WatchedGame(string Process, string Label, string? Title = null);

/// <summary>Folders the scan reads. The self-test points them at a scratch folder.</summary>
public sealed record GamePaths(string AppData, string LocalAppData, string UserProfile, string? SteamRoot, string EpicManifests, string RiotMetadata, string ProgramFiles,
    string ProgramFilesX86 = @"C:\Program Files (x86)", string SystemDrive = "C:")
{
    public static GamePaths Real(ISystemApi s) => new(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
        (s.RegGet(RegRoot.HKCU, @"Software\Valve\Steam", "SteamPath") as string)?.Replace('/', '\\'),
        @"C:\ProgramData\Epic\EpicGamesLauncher\Data\Manifests",
        @"C:\ProgramData\Riot Games\Metadata",
        Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
        Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),
        Environment.GetEnvironmentVariable("SystemDrive") ?? "C:");
}

public static class SteamLibrary
{
    public static string? InstallDir(string? steamRoot, string appId)
    {
        if (steamRoot is null || !Directory.Exists(steamRoot)) return null;
        var libraries = new List<string> { steamRoot };
        var folders = Path.Combine(steamRoot, "steamapps", "libraryfolders.vdf");
        if (File.Exists(folders))
            libraries.AddRange(Regex.Matches(File.ReadAllText(folders), "\"path\"\\s+\"([^\"]+)\"").Select(m => m.Groups[1].Value.Replace(@"\\", @"\")));
        foreach (var library in libraries.Distinct(StringComparer.OrdinalIgnoreCase))
        {
            var manifest = Path.Combine(library, "steamapps", $"appmanifest_{appId}.acf");
            if (!File.Exists(manifest)) continue;
            var dir = Regex.Match(File.ReadAllText(manifest), "\"installdir\"\\s+\"([^\"]+)\"").Groups[1].Value;
            if (dir.Length > 0) return Path.Combine(library, "steamapps", "common", dir);
        }
        return null;
    }
}

public static class EpicLibrary
{
    /// <summary>Install folder and launch link of an Epic game, from the launcher's own manifests.</summary>
    public static (string Folder, string Launch)? Find(string manifestDir, string appName)
    {
        if (!Directory.Exists(manifestDir)) return null;
        foreach (var item in Directory.GetFiles(manifestDir, "*.item"))
        {
            try
            {
                using var doc = JsonDocument.Parse(File.ReadAllText(item));
                var root = doc.RootElement;
                if (Str(root, "AppName") != appName || Str(root, "InstallLocation") is not { Length: > 0 } folder) continue;
                var id = $"{Str(root, "CatalogNamespace")}%3A{Str(root, "CatalogItemId")}%3A{appName}";
                return (folder, $"com.epicgames.launcher://apps/{id}?action=launch&silent=true");
            }
            catch (Exception ex) when (ex is JsonException or IOException or UnauthorizedAccessException or InvalidOperationException)
            {
                // A damaged manifest is skipped.
            }
        }
        return null;

        static string? Str(JsonElement e, string name) => e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;
    }
}

public static class Games
{
    public const string SteamLabel = "Steam";

    /// <summary>What the game watcher looks for. Java is shared by many apps: its window title tells Minecraft apart.</summary>
    public static readonly WatchedGame[] Watched =
    [
        new("VALORANT-Win64-Shipping", "Valorant"),
        new(FortniteFiles.ProcessName, "Fortnite"),
        new("javaw", "Minecraft", "Minecraft|Lunar Client"),
        new("Minecraft.Windows", "Minecraft"),
        new("RobloxPlayerBeta", "Roblox"),
        new("League of Legends", "League of Legends"),
        new("cs2", "Counter-Strike 2"),
        new("RocketLeague", "Rocket League"),
        new("r5apex", "Apex Legends"),
        new("r5apex_dx12", "Apex Legends"),
        .. GameCatalog.Specs.SelectMany(s => s.Processes.Select(p => new WatchedGame(p, s.Label))),
    ];

    /// <summary>Every game the app knows: Valorant, Fortnite, the six with their own page logic, and the catalog.</summary>
    public static int SupportedCount => 8 + GameCatalog.Specs.Length;

    /// <summary>All games beyond Valorant and Fortnite, in the order the library shows them.</summary>
    public static List<GameInfo> Scan(GamePaths paths, int screenHz) =>
    [
        Minecraft(paths),
        Roblox(paths, screenHz),
        LeagueOfLegends(paths),
        CounterStrike(paths),
        RocketLeague(paths),
        Apex(paths),
        .. GameCatalog.Specs.Select(spec => GameCatalog.Build(spec, paths)),
    ];

    private static IEnumerable<string> JavaRuntimes(string runtimeRoot)
    {
        // <root>\<runtime>\windows-x64\<runtime>\bin\javaw.exe, as the Minecraft launcher lays them out.
        if (!Directory.Exists(runtimeRoot)) yield break;
        foreach (var runtime in Directory.GetDirectories(runtimeRoot))
        {
            var name = Path.GetFileName(runtime);
            var exe = Path.Combine(runtime, "windows-x64", name, "bin", "javaw.exe");
            if (File.Exists(exe)) yield return exe;
        }
    }

    public static GameInfo Minecraft(GamePaths p)
    {
        var game = new GameInfo
        {
            Key = "minecraft", Label = "Minecraft", Icon = "\uE7FC", Qos = false, Genre = Genre.Survival,
            Intro = "Minecraft Java range ses réglages dans options.txt : Shanksito Tweaker peut les changer, jeu fermé. Sur portable, forcer le GPU dédié pour Java est souvent le plus gros gain.",
        };
        game.Exes.AddRange(JavaRuntimes(Path.Combine(p.LocalAppData, "Packages", "Microsoft.4297127D64EC6_8wekyb3d8bbwe", "LocalCache", "Local", "runtime")));
        game.Exes.AddRange(JavaRuntimes(Path.Combine(p.AppData, ".minecraft", "runtime")));
        var lunarJre = Path.Combine(p.UserProfile, ".lunarclient", "jre");
        if (Directory.Exists(lunarJre))
            game.Exes.AddRange(Directory.GetDirectories(lunarJre).SelectMany(Directory.GetDirectories)
                .Select(d => Path.Combine(d, "bin", "javaw.exe")).Where(File.Exists));
        var lunar = Directory.Exists(Path.Combine(p.UserProfile, ".lunarclient")) || Directory.Exists(Path.Combine(p.AppData, "lunarclient"));
        var launcher = Directory.Exists(Path.Combine(p.LocalAppData, "Packages", "Microsoft.4297127D64EC6_8wekyb3d8bbwe"));
        var bedrock = Directory.Exists(Path.Combine(p.LocalAppData, "Packages", "Microsoft.MinecraftUWP_8wekyb3d8bbwe"))
            || Directory.Exists(Path.Combine(p.AppData, "Minecraft Bedrock"));
        var options = Path.Combine(p.AppData, ".minecraft", "options.txt");

        var editions = new List<string>();
        if (launcher || File.Exists(options)) editions.Add("Java");
        if (lunar) editions.Add("Lunar Client");
        if (bedrock) editions.Add("Bedrock");
        game.Platform = string.Join(" · ", editions);
        game.Installed = editions.Count > 0;
        game.Launch = launcher ? @"shell:AppsFolder\Microsoft.4297127D64EC6_8wekyb3d8bbwe!Minecraft"
            : lunar ? @"shell:AppsFolder\com.moonsworth.client"
            : bedrock ? "minecraft://" : null;

        if (File.Exists(options))
        {
            game.SettingsFile = options;
            var text = Ini.Read(options).Text;
            string? V(string key) => SettingsText.Get(SettingsFormat.Colon, text, "", key);
            int? N(string key) => int.TryParse(V(key), out var n) ? n : null;
            var render = N("renderDistance");
            var simulation = N("simulationDistance");
            var particles = N("particles");
            game.Detected.Add(new("Distance d'affichage", "12 chunks ou moins", render is null ? null : $"{render} chunks", render is null ? null : render <= 12));
            game.Detected.Add(new("Distance de simulation", "8 chunks ou moins", simulation is null ? null : $"{simulation} chunks", simulation is null ? null : simulation <= 8));
            game.Detected.Add(new("Particules", "Minimales", particles switch { 0 => "toutes", 1 => "réduites", 2 => "minimales", _ => null }, particles is null ? null : particles == 2));
            game.Detected.Add(new("Nuages", "Désactivés", V("renderClouds")?.Trim('"') switch { "false" => "désactivés", "fast" => "rapides", "true" => "détaillés", _ => null }, V("renderClouds") is null ? null : V("renderClouds") == "\"false\""));
            game.Detected.Add(new("V-Sync", "Désactivée", V("enableVsync") switch { "true" => "activée", "false" => "désactivée", _ => null }, V("enableVsync") is null ? null : V("enableVsync") == "false"));
            game.Detected.Add(new("Plein écran", "Activé", V("fullscreen") switch { "true" => "activé", "false" => "fenêtré", _ => null }, V("fullscreen") is null ? null : V("fullscreen") == "true"));

            IniTweak Make(string id, string title, string why, string gain, bool recommended, params IniEdit[] edits) => new()
            {
                Id = id, Group = "Minecraft", Title = title, Why = why + " Jeu fermé, actif au prochain lancement.",
                Gain = gain, Recommended = recommended, File = options, GameProcess = "javaw", Format = SettingsFormat.Colon, Edits = edits,
            };
            game.FileTweaks.Add(Make("mc_view_distance", "Distance d'affichage 12, simulation 8",
                "Chaque chunk de plus se calcule et se dessine : c'est le réglage qui pèse le plus. 12 suffit pour voir loin en partie.",
                "Le plus gros gain de FPS du jeu", true, new("", "renderDistance", "12"), new("", "simulationDistance", "8")));
            game.FileTweaks.Add(Make("mc_light_effects", "Particules, ombres et nuages allégés",
                "Particules minimales, ombres des entités et nuages coupés, fondu des biomes réduit, entités affichées à distance normale.",
                "Moins de chutes en combat et en ferme", true,
                new("", "particles", "2"), new("", "entityShadows", "false"), new("", "renderClouds", "\"false\""),
                new("", "biomeBlendRadius", "1"), new("", "entityDistanceScaling", "1.0")));
            game.FileTweaks.Add(Make("mc_chunk_threads", "Chunks construits en arrière-plan",
                "Les chunks se préparent sur d'autres cœurs au lieu de bloquer l'image en cours.",
                "Moins de micro-saccades en mouvement", true, new IniEdit("", "prioritizeChunkUpdates", "0")));
            game.FileTweaks.Add(Make("mc_vsync_off", "Couper la V-Sync",
                "La synchronisation verticale ajoute de la latence et bride les FPS à l'écran.",
                "Latence plus basse", true, new IniEdit("", "enableVsync", "false")));
            game.FileTweaks.Add(Make("mc_fullscreen", "Plein écran",
                "En plein écran, le jeu passe devant tout le reste au lieu de partager l'écran avec le bureau.",
                "FPS plus stables", false, new IniEdit("", "fullscreen", "true")));
        }

        game.InGame.Add(new("Graphismes", "Rapides"));
        game.InGame.Add(new("Lissage de la lumière", "Désactivé si tes FPS chutent"));
        game.InGame.Add(new("Limite d'images", "Illimitée, ou la fréquence de ton écran"));
        if (bedrock)
        {
            game.InGame.Add(new("Bedrock : distance de rendu", "12 à 16 chunks"));
            game.InGame.Add(new("Bedrock : graphismes élaborés, ciel élaboré", "Désactivés"));
            game.InGame.Add(new("Bedrock : V-Sync", "Désactivée"));
        }
        game.Advice.Add(new("Sodium (Fabric) ou un client optimisé", lunar
            ? "Tu as Lunar Client : il embarque déjà des optimisations de rendu. Pour du vanilla, Sodium reste le plus gros gain possible."
            : "Le plus gros gain possible sur Java : Sodium refait le moteur de rendu. Installe-le avec Fabric ou prends un pack prêt comme Fabulously Optimized."));
        game.Advice.Add(new("Mémoire allouée", "4 à 6 Go dans ton launcher. Plus ne sert à rien en vanilla et peut causer des saccades."));
        return game;
    }

    /// <summary>Roblox frame-rate choices; anything else in the file is not offered.</summary>
    private static readonly int[] RobloxCaps = [60, 120, 144, 240];

    public static GameInfo Roblox(GamePaths p, int screenHz)
    {
        var game = new GameInfo
        {
            Key = "roblox", Label = "Roblox", Icon = "\uE7FC", Platform = "Roblox", Genre = Genre.Casual, CpuPriority = false,
            Intro = "Roblox garde sa limite de FPS et son plein écran dans un fichier sur ce PC : Shanksito Tweaker peut les changer, Roblox fermé.",
        };
        var versions = Path.Combine(p.LocalAppData, "Roblox", "Versions");
        if (Directory.Exists(versions))
        {
            // Each update adds a folder; only the newest player is the one that runs.
            var latest = Directory.GetDirectories(versions).Select(d => Path.Combine(d, "RobloxPlayerBeta.exe")).Where(File.Exists)
                .OrderByDescending(File.GetLastWriteTimeUtc).FirstOrDefault();
            if (latest is not null)
            {
                game.Exes.Add(latest);
                game.Launch = latest;
            }
        }
        var settings = Path.Combine(p.LocalAppData, "Roblox", "GlobalBasicSettings_13.xml");
        game.Installed = game.Exes.Count > 0;
        if (File.Exists(settings))
        {
            game.SettingsFile = settings;
            var text = Ini.Read(settings).Text;
            string? V(string key) => SettingsText.Get(SettingsFormat.RobloxXml, text, "", key);
            var cap = int.TryParse(V("FramerateCap"), out var c) ? c : (int?)null;
            var target = RobloxCaps.Where(r => r <= Math.Max(screenHz, 60)).Max();
            var quality = V("SavedQualityLevel");
            game.Detected.Add(new("Limite de FPS", $"{target} : la fréquence de ton écran", cap is null ? null : cap <= 0 ? "illimitée" : $"{cap}", cap is null ? null : cap <= 0 || cap >= target));
            game.Detected.Add(new("Plein écran", "Activé", V("Fullscreen") switch { "true" => "activé", "false" => "fenêtré", _ => null }, V("Fullscreen") is null ? null : V("Fullscreen") == "true"));
            game.Detected.Add(new("Qualité graphique", "Manuelle et basse si tes FPS chutent", quality is null ? null : $"{Regex.Match(quality, @"\d+").Value} sur 10", null));

            IniTweak Make(string id, string title, string why, string gain, bool recommended, params IniEdit[] edits) => new()
            {
                Id = id, Group = "Roblox", Title = title, Why = why + " Roblox fermé, actif au prochain lancement.",
                Gain = gain, Recommended = recommended, File = settings, GameProcess = "RobloxPlayerBeta", Format = SettingsFormat.RobloxXml, Edits = edits,
            };
            if (cap is not null)
                game.FileTweaks.Add(Make("rb_fps_cap", $"Limite de FPS à {target}",
                    $"Roblox est bridé à {(cap <= 0 ? "aucune limite" : $"{cap} FPS")} : la limite suit maintenant ton écran {screenHz} Hz.",
                    "Image plus fluide", cap > 0 && cap < target, new IniEdit("", "FramerateCap", target.ToString(CultureInfo.InvariantCulture))));
            if (V("Fullscreen") is not null)
                game.FileTweaks.Add(Make("rb_fullscreen", "Plein écran",
                    "Le même effet que la touche F11, gardé d'une partie à l'autre.",
                    "FPS plus stables", true, new IniEdit("", "Fullscreen", "true")));
        }
        game.InGame.Add(new("Mode graphique", "Manuel, puis 1 à 4 barres si tes FPS chutent en partie chargée"));
        game.InGame.Add(new("Limite d'images", "La fréquence de ton écran"));
        game.Advice.Add(new("GPU dédié après une mise à jour", "Roblox s'installe dans un nouveau dossier à chaque mise à jour : relance l'analyse après une mise à jour pour garder le GPU dédié."));
        return game;
    }

    public static GameInfo LeagueOfLegends(GamePaths p)
    {
        var game = new GameInfo
        {
            Key = "lol", Label = "League of Legends", Icon = "\uE7FC", Platform = "Riot", Genre = Genre.Moba, CpuPriority = false,
            Intro = "League of Legends synchronise ses réglages avec ton compte Riot : ils se changent dans le jeu. L'app règle Windows pour le jeu et suit tes parties.",
        };
        var yaml = Path.Combine(p.RiotMetadata, "league_of_legends.live", "league_of_legends.live.product_settings.yaml");
        if (File.Exists(yaml))
        {
            var root = Regex.Match(File.ReadAllText(yaml), "product_install_full_path:\\s*\"?([^\"\\r\\n]+)").Groups[1].Value.Replace('/', '\\');
            var exe = Path.Combine(root, "Game", "League of Legends.exe");
            if (root.Length > 0 && File.Exists(exe))
            {
                game.Exes.Add(exe);
                game.Installed = true;
                game.Launch = "riot:league_of_legends";
            }
        }
        game.InGame.Add(new("Mode fenêtre", "Plein écran"));
        game.InGame.Add(new("Limite d'images", "La fréquence de ton écran, ou Illimitée"));
        game.InGame.Add(new("Attendre la synchro verticale", "Désactivé"));
        game.InGame.Add(new("Qualité des personnages, de l'environnement, des effets", "Basse à moyenne"));
        game.InGame.Add(new("Qualité des ombres", "Désactivées ou basses"));
        game.InGame.Add(new("Anticrénelage", "Désactivé"));
        return game;
    }

    private static GameInfo SteamGame(GamePaths p, string key, string label, string appId, string[] exes, string intro, Genre genre)
    {
        var game = new GameInfo { Key = key, Label = label, Icon = "\uE7FC", Intro = intro, Genre = genre };
        if (SteamLibrary.InstallDir(p.SteamRoot, appId) is { } dir)
        {
            game.Exes.AddRange(exes.Select(e => Path.Combine(dir, e)).Where(File.Exists));
            if (game.Exes.Count > 0)
            {
                game.Installed = true;
                game.Platform = "Steam";
                game.Launch = $"steam://rungameid/{appId}";
                game.KeepOpen = SteamLabel;
            }
        }
        return game;
    }

    public static GameInfo CounterStrike(GamePaths p)
    {
        var game = SteamGame(p, "cs2", "Counter-Strike 2", "730", [@"game\bin\win64\cs2.exe"],
            "Counter-Strike 2 garde ses réglages dans Steam : ils se changent dans le jeu. L'app règle Windows pour le jeu et suit tes parties.", Genre.Shooter);
        game.InGame.Add(new("Mode d'affichage", "Plein écran, à la fréquence maximale de l'écran"));
        game.InGame.Add(new("Augmenter le contraste des joueurs", "Activé"));
        game.InGame.Add(new("Synchronisation verticale", "Désactivée"));
        game.InGame.Add(new("NVIDIA Reflex", "Activé + Boost"));
        game.InGame.Add(new("Ombres", "Moyennes : les ombres des joueurs restent visibles"));
        game.InGame.Add(new("Détails des modèles, textures, shaders, particules", "Bas"));
        game.InGame.Add(new("FidelityFX Super Resolution", "Désactivé, sauf si ton GPU est à la peine"));
        return game;
    }

    public static GameInfo RocketLeague(GamePaths p)
    {
        const string exe = @"Binaries\Win64\RocketLeague.exe";
        var game = SteamGame(p, "rocketleague", "Rocket League", "252950", [exe],
            "Rocket League se règle dans le jeu. L'app règle Windows pour le jeu et suit tes parties.", Genre.Racing);
        if (!game.Installed && EpicLibrary.Find(p.EpicManifests, "Sugar") is { } epic && File.Exists(Path.Combine(epic.Folder, exe)))
        {
            game.Exes.Add(Path.Combine(epic.Folder, exe));
            game.Installed = true;
            game.Platform = "Epic";
            game.Launch = epic.Launch;
            game.KeepOpen = GameSession.EpicLabel;
        }
        game.InGame.Add(new("Mode d'affichage", "Plein écran"));
        game.InGame.Add(new("Limite d'images", "La fréquence de ton écran ou plus"));
        game.InGame.Add(new("V-Sync", "Désactivée"));
        game.InGame.Add(new("Qualité de rendu", "Haute performance"));
        game.InGame.Add(new("Détail du monde", "Performance"));
        game.InGame.Add(new("Occlusion ambiante, profondeur de champ, bloom, effets météo", "Désactivés"));
        return game;
    }

    public static GameInfo Apex(GamePaths p)
    {
        var game = SteamGame(p, "apex", "Apex Legends", "1172470", ["r5apex_dx12.exe", "r5apex.exe"],
            "Apex Legends se règle dans le jeu. L'app règle Windows pour le jeu et suit tes parties.", Genre.Shooter);
        var ea = Path.Combine(p.ProgramFiles, "EA Games", "Apex");
        if (!game.Installed && Directory.Exists(ea))
        {
            game.Exes.AddRange(new[] { "r5apex_dx12.exe", "r5apex.exe" }.Select(e => Path.Combine(ea, e)).Where(File.Exists));
            game.Installed = game.Exes.Count > 0;
            game.Platform = game.Installed ? "EA app" : "";
        }
        game.InGame.Add(new("Mode d'affichage", "Plein écran"));
        game.InGame.Add(new("V-Sync", "Désactivée"));
        game.InGame.Add(new("NVIDIA Reflex", "Activé + Boost"));
        game.InGame.Add(new("Ombres du soleil et des projecteurs", "Basses ou désactivées"));
        game.InGame.Add(new("Effets, ragdolls, détails des modèles", "Bas"));
        game.InGame.Add(new("Budget de textures", "Selon ta mémoire vidéo : moitié de ta VRAM au plus"));
        return game;
    }
}
