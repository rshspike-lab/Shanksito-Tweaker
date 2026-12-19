namespace ShanksitoTweaker.Core;

public enum Genre { Shooter, Moba, Racing, OpenWorld, Survival, Casual }

/// <summary>
/// One game known by its install records only. The app never writes in these games' files:
/// it finds them, sets Windows up for their exe, follows matches and gives the settings to make in game.
/// A wrong path only means the game is not found: nothing breaks.
/// </summary>
public sealed record GameSpec(
    string Key,
    string Label,
    Genre Genre,
    string[] Processes,
    (string App, string[] Exes)[]? Steam = null,
    (string App, string[] Exes)? Epic = null,
    string[]? Paths = null,
    (string Label, string Want)[]? Extra = null,
    bool CpuPriority = true);

public static class GameCatalog
{
    public static string GenreLabel(Genre genre) => genre switch
    {
        Genre.Shooter => "FPS et battle royale",
        Genre.Moba => "MOBA et stratégie",
        Genre.Racing => "Course et sport",
        Genre.OpenWorld => "Monde ouvert et RPG",
        Genre.Survival => "Survie et coop",
        _ => "Détente et indés",
    };

    public static readonly GameSpec[] Specs =
    [
        // Competitive shooters and battle royales.
        new("cod", "Call of Duty", Genre.Shooter, ["cod"],
            Steam: [("1938090", ["cod.exe"])],
            Paths: [@"{PF86}\Call of Duty\_retail_\cod.exe", @"{C}\Call of Duty\_retail_\cod.exe"],
            Extra: [("Diffusion de textures à la demande", "Désactivée : moins de saccades et de bande passante prise en partie")],
            CpuPriority: false),
        new("overwatch", "Overwatch 2", Genre.Shooter, ["Overwatch"],
            Steam: [("2357570", ["Overwatch.exe"])],
            Paths: [@"{PF86}\Overwatch\_retail_\Overwatch.exe", @"{C}\Overwatch\_retail_\Overwatch.exe"],
            Extra: [("Réduire la mise en mémoire tampon", "Activé")]),
        new("marvelrivals", "Marvel Rivals", Genre.Shooter, ["Marvel-Win64-Shipping"],
            Steam: [("2767030", [@"MarvelGame\Marvel\Binaries\Win64\Marvel-Win64-Shipping.exe"])]),
        new("thefinals", "THE FINALS", Genre.Shooter, ["Discovery"],
            Steam: [("2073850", ["Discovery.exe"])]),
        new("r6", "Rainbow Six Siege", Genre.Shooter, ["RainbowSix", "RainbowSix_Vulkan"],
            Steam: [("359550", ["RainbowSix.exe", "RainbowSix_Vulkan.exe"])],
            Paths: [@"{PF86}\Ubisoft\Ubisoft Game Launcher\games\Tom Clancy's Rainbow Six Siege\RainbowSix.exe"]),
        new("pubg", "PUBG: Battlegrounds", Genre.Shooter, ["TslGame"],
            Steam: [("578080", [@"TslGame\Binaries\Win64\TslGame.exe"])]),
        new("tarkov", "Escape from Tarkov", Genre.Shooter, ["EscapeFromTarkov"],
            Paths: [@"{C}\Battlestate Games\EFT\EscapeFromTarkov.exe", @"{C}\Battlestate Games\Escape from Tarkov\EscapeFromTarkov.exe"],
            Extra: [("Post-FX", "Désactivé")]),
        new("hunt", "Hunt: Showdown 1896", Genre.Shooter, ["HuntGame"],
            Steam: [("594650", [@"bin\win_x64\HuntGame.exe", "HuntGame.exe"])]),
        new("bf6", "Battlefield 6", Genre.Shooter, ["bf6"],
            Steam: [("2807960", ["bf6.exe"])]),
        new("bf2042", "Battlefield 2042", Genre.Shooter, ["BF2042"],
            Steam: [("1517290", ["BF2042.exe"])]),
        new("halo", "Halo Infinite", Genre.Shooter, ["HaloInfinite"],
            Steam: [("1240440", ["HaloInfinite.exe"])]),
        new("destiny2", "Destiny 2", Genre.Shooter, ["destiny2"],
            Steam: [("1085660", ["destiny2.exe"])]),
        new("tf2", "Team Fortress 2", Genre.Shooter, ["tf_win64", "tf"],
            Steam: [("440", ["tf_win64.exe", "tf.exe"])]),
        new("naraka", "Naraka: Bladepoint", Genre.Shooter, ["NarakaBladepoint"],
            Steam: [("1203220", ["NarakaBladepoint.exe"])]),
        new("combatmaster", "Combat Master", Genre.Shooter, ["CombatMaster"],
            Steam: [("2281730", ["CombatMaster.exe"])]),
        new("1v1lol", "1v1.LOL", Genre.Shooter, ["1v1_LOL"],
            Steam: [("2305790", ["1v1_LOL.exe"])]),
        new("aimlabs", "Aimlabs", Genre.Shooter, ["AimLab_tb"],
            Steam: [("714010", ["AimLab_tb.exe"])],
            Extra: [("Sensibilité", "La même qu'en jeu : Aimlabs sait la convertir depuis tes jeux")]),

        // MOBA.
        new("dota2", "Dota 2", Genre.Moba, ["dota2"],
            Steam: [("570", [@"game\bin\win64\dota2.exe"])]),
        new("deadlock", "Deadlock", Genre.Moba, ["deadlock"],
            Steam: [("1422450", [@"game\bin\win64\deadlock.exe"])]),

        // Racing and sport.
        new("forza5", "Forza Horizon 5", Genre.Racing, ["ForzaHorizon5"],
            Steam: [("1551360", ["ForzaHorizon5.exe"])]),
        new("beamng", "BeamNG.drive", Genre.Racing, ["BeamNG.drive.x64"],
            Steam: [("284160", [@"Bin64\BeamNG.drive.x64.exe", "BeamNG.drive.exe"])]),
        new("drifthorizon", "Drift Horizon Online", Genre.Racing, ["Drift Horizon"],
            Steam: [("491280", ["Drift Horizon.exe"])]),
        new("skate", "skate.", Genre.Racing, ["Skate"],
            Steam: [("3354750", ["Skate.exe"])]),

        // Open worlds and RPG.
        new("gta5", "Grand Theft Auto V", Genre.OpenWorld, ["GTA5", "GTA5_Enhanced"],
            Steam: [("271590", ["GTA5.exe"]), ("3240220", ["GTA5_Enhanced.exe"])],
            Paths: [@"{PF}\Rockstar Games\Grand Theft Auto V\GTA5.exe", @"{PF}\Epic Games\GTAV\GTA5.exe"],
            Extra: [("Densité de population, herbe", "Moyennes : gros gain en ville et en campagne")]),
        new("cyberpunk", "Cyberpunk 2077", Genre.OpenWorld, ["Cyberpunk2077"],
            Steam: [("1091500", [@"bin\x64\Cyberpunk2077.exe"])]),
        new("eldenring", "Elden Ring", Genre.OpenWorld, ["eldenring"],
            Steam: [("1245620", [@"Game\eldenring.exe"])]),
        new("genshin", "Genshin Impact", Genre.OpenWorld, ["GenshinImpact"],
            Paths: [@"{PF}\HoYoPlay\games\Genshin Impact game\GenshinImpact.exe", @"{PF}\Genshin Impact\Genshin Impact game\GenshinImpact.exe"]),
        new("starrail", "Honkai: Star Rail", Genre.OpenWorld, ["StarRail"],
            Paths: [@"{PF}\HoYoPlay\games\Star Rail Games\StarRail.exe", @"{PF}\Star Rail\Games\StarRail.exe"]),
        new("zzz", "Zenless Zone Zero", Genre.OpenWorld, ["ZenlessZoneZero"],
            Paths: [@"{PF}\HoYoPlay\games\ZenlessZoneZero Game\ZenlessZoneZero.exe"]),

        // Survival and co-op.
        new("rust", "Rust", Genre.Survival, ["RustClient"],
            Steam: [("252490", ["RustClient.exe"])]),
        new("palworld", "Palworld", Genre.Survival, ["Palworld-Win64-Shipping"],
            Steam: [("1623730", [@"Pal\Binaries\Win64\Palworld-Win64-Shipping.exe"])]),
        new("seaofthieves", "Sea of Thieves", Genre.Survival, ["SoTGame"],
            Steam: [("1172620", ["SoTGame.exe"])]),
        new("repo", "R.E.P.O.", Genre.Survival, ["REPO"],
            Steam: [("3241660", ["REPO.exe"])]),
        new("schedule1", "Schedule I", Genre.Survival, ["Schedule I"],
            Steam: [("3164500", ["Schedule I.exe"])]),

        // Casual and indies.
        new("amongus", "Among Us", Genre.Casual, ["Among Us"],
            Steam: [("945360", ["Among Us.exe"])]),
        new("geometrydash", "Geometry Dash", Genre.Casual, ["GeometryDash"],
            Steam: [("322170", ["GeometryDash.exe"])]),
        new("brawlhalla", "Brawlhalla", Genre.Casual, ["Brawlhalla"],
            Steam: [("291550", ["Brawlhalla.exe"])]),
        new("buckshot", "Buckshot Roulette", Genre.Casual, ["Buckshot Roulette"],
            Steam: [("2835570", [@"Buckshot Roulette_windows\Buckshot Roulette.exe"])]),
    ];

    /// <summary>What to set in game, by kind of game. The same advice a good guide gives, without the placebo.</summary>
    public static IEnumerable<ChecklistItem> Guide(Genre genre)
    {
        yield return new("Mode d'affichage", "Plein écran, à la fréquence maximale de ton écran");
        switch (genre)
        {
            case Genre.Shooter:
                yield return new("Limite d'images", "La fréquence de ton écran, ou illimitée si ton PC suit sans chauffer");
                yield return new("V-Sync", "Désactivée : elle ajoute de la latence");
                yield return new("NVIDIA Reflex ou AMD Anti-Lag", "Activé, avec Boost sur PC fixe");
                yield return new("Ombres", "Basses, sauf si elles t'aident à repérer les joueurs");
                yield return new("Effets, post-traitement, flou de mouvement", "Bas ou désactivés : rien d'utile pour viser");
                yield return new("Textures", "Selon ta mémoire vidéo : elles coûtent peu en FPS tant que la VRAM suit");
                yield return new("DLSS, FSR ou XeSS", "Qualité seulement si ta carte graphique est à fond");
                break;
            case Genre.Moba:
                yield return new("Limite d'images", "La fréquence de ton écran");
                yield return new("V-Sync", "Désactivée");
                yield return new("Ombres, effets, anticrénelage", "Bas : la lisibilité des combats compte plus");
                break;
            case Genre.Racing:
                yield return new("V-Sync", "Désactivée, ou G-Sync / FreeSync si ton écran le gère");
                yield return new("Limite d'images", "La fréquence de ton écran");
                yield return new("Ombres, reflets", "Moyens : gros gain, peu de différence à pleine vitesse");
                yield return new("Flou de mouvement", "Désactivé");
                break;
            case Genre.OpenWorld:
                yield return new("DLSS, FSR ou XeSS", "Qualité : le plus gros gain sur les gros jeux récents");
                yield return new("Ray tracing", "Désactivé si tu cherches des FPS");
                yield return new("Ombres, distance de vue, foule, végétation", "Moyennes");
                yield return new("Génération d'images", "Seulement si tu dépasses déjà 60 FPS sans elle");
                break;
            case Genre.Survival:
                yield return new("Distance d'affichage", "Modérée : chaque palier coûte cher");
                yield return new("Herbe, végétation", "Basses : moins de cachettes pour les autres, plus de FPS");
                yield return new("Ombres", "Moyennes");
                yield return new("DLSS, FSR ou XeSS", "Qualité si ta carte graphique est à fond");
                break;
            default:
                yield return new("Limite d'images", "La fréquence de ton écran : plus fluide n'apporte rien, et le PC chauffe moins");
                yield return new("V-Sync", "Selon ton goût : utile contre les déchirures d'image si tu ne cherches pas la latence minimale");
                break;
        }
    }

    public static GameInfo Build(GameSpec spec, GamePaths p)
    {
        var game = new GameInfo
        {
            Key = spec.Key, Label = spec.Label, Icon = "\uE7FC", Genre = spec.Genre, Qos = false, CpuPriority = spec.CpuPriority,
            Intro = $"{spec.Label} se règle dans le jeu. L'app prépare Windows pour lui (GPU dédié, plein écran, priorité), suit tes parties et te donne les réglages qui comptent.",
        };
        foreach (var (app, exes) in spec.Steam ?? [])
        {
            if (SteamLibrary.InstallDir(p.SteamRoot, app) is not { } dir) continue;
            var found = exes.Select(e => Path.Combine(dir, e)).Where(File.Exists).ToList();
            if (found.Count == 0) continue;
            game.Exes.AddRange(found);
            game.Platform = "Steam";
            game.Launch ??= $"steam://rungameid/{app}";
            game.KeepOpen = Games.SteamLabel;
        }
        if (spec.Epic is { } epic && EpicLibrary.Find(p.EpicManifests, epic.App) is { } install)
        {
            var found = epic.Exes.Select(e => Path.Combine(install.Folder, e)).Where(File.Exists).ToList();
            if (found.Count > 0)
            {
                game.Exes.AddRange(found);
                game.Platform = game.Platform.Length > 0 ? game.Platform + " · Epic" : "Epic";
                game.Launch ??= install.Launch;
                game.KeepOpen ??= GameSession.EpicLabel;
            }
        }
        foreach (var path in spec.Paths ?? [])
        {
            var exe = Expand(path, p);
            if (!File.Exists(exe) || game.Exes.Contains(exe, StringComparer.OrdinalIgnoreCase)) continue;
            game.Exes.Add(exe);
            if (game.Platform.Length == 0) game.Platform = "Installé";
        }
        game.Installed = game.Exes.Count > 0;
        game.InGame.AddRange(Guide(spec.Genre));
        foreach (var (label, want) in spec.Extra ?? []) game.InGame.Add(new(label, want));
        return game;
    }

    private static string Expand(string path, GamePaths p) => path
        .Replace("{PF86}", p.ProgramFilesX86)
        .Replace("{PF}", p.ProgramFiles)
        .Replace("{LOCAL}", p.LocalAppData)
        .Replace("{ROAMING}", p.AppData)
        .Replace("{USER}", p.UserProfile)
        .Replace("{C}", p.SystemDrive);
}
