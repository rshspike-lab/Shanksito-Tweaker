using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.Win32;

namespace ShanksitoTweaker.Core;

public static class Catalog
{
    private const string Gfx = @"SYSTEM\CurrentControlSet\Control\GraphicsDrivers";
    private const string Dwm = @"SOFTWARE\Microsoft\Windows\Dwm";
    private const string GameBar = @"Software\Microsoft\GameBar";
    private const string GpuPrefs = @"Software\Microsoft\DirectX\UserGpuPreferences";

    private static RegEdit Dword(RegRoot root, string path, string name, int value) =>
        new(root, path, name, value, RegistryValueKind.DWord);

    private const string Multimedia = @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Multimedia\SystemProfile";
    private const string Ifeo = @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Image File Execution Options";

    private static RegEdit Str(RegRoot root, string path, string name, string value) =>
        new(root, path, name, value, RegistryValueKind.String);

    /// <summary>Games with their own per-exe tweaks. The ids keep the Valorant ones from 1.0, so their backups still match.</summary>
    private static IEnumerable<(string Key, string Label, string[] Exes, bool Qos, bool CpuPriority)> Games(string? valorantExe, string? fortniteExe, IEnumerable<GameInfo>? library)
    {
        // Vanguard watches Valorant closely: no priority change offered there.
        if (valorantExe is not null) yield return ("valorant", "Valorant", [valorantExe], true, false);
        if (fortniteExe is not null) yield return ("fortnite", "Fortnite", [fortniteExe], true, true);
        foreach (var game in library ?? [])
            if (game.Installed && game.Exes.Count > 0) yield return (game.Key, game.Label, game.Exes.ToArray(), game.Qos, game.CpuPriority);
    }

    /// <summary>Windows settings for one game's exe: GPU, full-screen handling and CPU priority. Shown on each game's page.</summary>
    public static List<Tweak> GameWindows(string? valorantExe, string? fortniteExe = null, IEnumerable<GameInfo>? library = null)
    {
        var list = new List<Tweak>();
        foreach (var (key, label, exes, _, cpu) in Games(valorantExe, fortniteExe, library))
        {
            list.Add(new RegistryTweak
            {
                Id = $"gpu_pref_{key}", Group = "Jeux", Title = $"Forcer le GPU dédié pour {label}",
                Why = key == "minecraft"
                    ? $"Java démarre souvent sur le GPU intégré des portables, et Minecraft tourne alors bien plus lentement. Appliqué aux {exes.Length} versions de Java trouvées."
                    : "Empêche Windows de lancer le jeu sur le GPU intégré, par exemple après une mise à jour.",
                Gain = key == "minecraft" ? "Énorme sur portable" : "Assurance", Recommended = true,
                Edits = exes.Select(exe => new RegEdit(RegRoot.HKCU, GpuPrefs, exe, "GpuPreference=2;", RegistryValueKind.String)).ToList(),
            });
            // Java is the one exe that is also other apps: these two stay with real game exes.
            if (key == "minecraft") continue;
            list.Add(new RegistryTweak
            {
                Id = $"fso_off_{key}", Group = "Jeux", Title = $"Couper les optimisations plein écran de {label}",
                Why = "Résultat variable : parfois moins de latence, parfois rien. Aucun fichier du jeu n'est modifié. À comparer dans Perf.",
                Gain = "-1 à +2 %", Risk = Risk.Moyen,
                Edits = exes.Select(exe => new RegEdit(RegRoot.HKCU, @"Software\Microsoft\Windows NT\CurrentVersion\AppCompatFlags\Layers", exe, "~ DISABLEDXMAXIMIZEDWINDOWEDMODE", RegistryValueKind.String)).ToList(),
            });
            if (cpu)
                list.Add(new RegistryTweak
                {
                    Id = $"cpu_prio_{key}", Group = "Jeux", Title = $"Priorité CPU haute pour {label}",
                    Why = "À chaque lancement, Windows fait passer le jeu avant les applis en fond. Aide surtout quand le processeur limite les FPS. Aucun fichier du jeu n'est touché.",
                    Gain = "Moins de chutes quand le CPU sature", Risk = Risk.Moyen,
                    Edits = exes.Select(Path.GetFileName).Distinct(StringComparer.OrdinalIgnoreCase)
                        .Select(name => Dword(RegRoot.HKLM, $@"{Ifeo}\{name}\PerfOptions", "CpuPriorityClass", 3)).ToList(),
                });
        }
        return list;
    }

    public static List<Tweak> Windows()
    {
        var list = new List<Tweak>
        {
            new PowerPlanTweak
            {
                Id = "power_high", Group = "Performance", Title = "Plan Performances élevées",
                Why = "Garde le CPU et le lien PCIe du GPU réveillés, là où « Utilisation normale » les laisse s'endormir. Sur portable ça chauffe un peu plus : compare avec l'onglet Perf.",
                Gain = "+3 à 10 % en combat", Recommended = true,
            },
            new RegistryTweak
            {
                Id = "game_mode", Group = "Performance", Title = "Activer le Mode Jeu Windows",
                Why = "Donne la priorité au jeu face aux applis en fond. Utile surtout quand beaucoup de choses tournent derrière.",
                Gain = "Moins de chutes de FPS", Recommended = true,
                Edits = [Dword(RegRoot.HKCU, GameBar, "AutoGameModeEnabled", 1), Dword(RegRoot.HKCU, GameBar, "AllowAutoGameMode", 1)],
            },
            new RegistryTweak
            {
                Id = "game_dvr_off", Group = "Performance", Title = "Couper l'enregistrement Xbox (Game DVR)",
                Why = "L'enregistrement en fond consomme du GPU pendant la partie.",
                Gain = "+1 à 3 %", Recommended = true,
                Edits =
                [
                    Dword(RegRoot.HKCU, @"System\GameConfigStore", "GameDVR_Enabled", 0),
                    Dword(RegRoot.HKCU, @"Software\Microsoft\Windows\CurrentVersion\GameDVR", "AppCaptureEnabled", 0),
                ],
            },
            new RegistryTweak
            {
                Id = "transparency_off", Group = "Performance", Title = "Couper la transparence Windows",
                Why = "Un peu de GPU et de RAM en moins pour le bureau, surtout avec deux écrans.",
                Gain = "Minime", Recommended = true,
                Edits = [Dword(RegRoot.HKCU, @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", "EnableTransparency", 0)],
            },
            new RegistryTweak
            {
                Id = "mpo_off", Group = "Stabilité GPU", Title = "Couper les Multi-Plane Overlays",
                Why = "Correctif documenté par NVIDIA contre les écrans noirs et scintillements sur plusieurs écrans. Utile si le Diagnostic signale des erreurs driver.",
                Gain = "Stabilité, pas de FPS", Reboot = true, Recommended = true, Risk = Risk.Moyen,
                Edits = [Dword(RegRoot.HKLM, Dwm, "OverlayTestMode", 5)],
            },
            new RegistryTweak
            {
                Id = "hags_on", Group = "Stabilité GPU", Title = "Planification GPU matérielle (HAGS)",
                Why = "Résultat variable selon le driver. À tester seul, puis à comparer dans Perf. Si des plantages apparaissent, à recouper.",
                Gain = "-2 à +3 %", Reboot = true, Risk = Risk.Moyen,
                Edits = [Dword(RegRoot.HKLM, Gfx, "HwSchMode", 2)],
            },
            new RegistryTweak
            {
                Id = "foreground_boost", Group = "Performance", Title = "Quantum CPU favorable au premier plan",
                Why = "Donne des tranches de temps CPU plus longues à la fenêtre active. Tweak très populaire, effet réel faible : à ne pas surestimer.",
                Gain = "0 à 1 %", Risk = Risk.Moyen,
                Edits = [Dword(RegRoot.HKLM, @"SYSTEM\CurrentControlSet\Control\PriorityControl", "Win32PrioritySeparation", 0x26)],
            },
        };
        list.AddRange(
        [
            new PowerValueTweak
            {
                Id = "usb_suspend_off", Group = "Périphériques", Title = "Couper la mise en veille USB (secteur)",
                Why = "Évite les micro-coupures de souris et de casque USB. S'applique au plan d'alimentation actif : à activer après avoir choisi le plan.",
                Gain = "Latence souris plus stable", Recommended = true,
                Sub = "2a737441-1930-4402-8d77-b2bebba308a3", Setting = "48e6b7a6-50f5-4782-a5d4-53bb8f07e226", Target = 0,
            },
            new PowerValueTweak
            {
                Id = "pcie_aspm_off", Group = "Performance", Title = "Couper l'économie du lien PCIe (secteur)",
                Why = "Le lien vers le GPU ne s'endort plus. Déjà inclus dans le plan Performances élevées : utile seulement si tu gardes un autre plan.",
                Gain = "Moins de micro-saccades", Risk = Risk.Moyen,
                Sub = "SUB_PCIEXPRESS", Setting = "ASPM", Target = 0,
            },
            new RegistryTweak
            {
                Id = "mouse_accel_off", Group = "Périphériques", Title = "Couper l'accélération souris Windows",
                Why = "Valorant utilise l'entrée brute, donc rien ne change en jeu. Rend seulement le bureau plus constant. Actif après reconnexion.",
                Gain = "Confort bureau", Reboot = true, Risk = Risk.Moyen,
                Edits =
                [
                    new RegEdit(RegRoot.HKCU, @"Control Panel\Mouse", "MouseSpeed", "0", RegistryValueKind.String),
                    new RegEdit(RegRoot.HKCU, @"Control Panel\Mouse", "MouseThreshold1", "0", RegistryValueKind.String),
                    new RegEdit(RegRoot.HKCU, @"Control Panel\Mouse", "MouseThreshold2", "0", RegistryValueKind.String),
                ],
            },
            new RegistryTweak
            {
                Id = "fast_startup_off", Group = "Stabilité GPU", Title = "Couper le démarrage rapide",
                Why = "Un arrêt remet alors vraiment les pilotes à zéro. Le PC démarre un peu moins vite.",
                Gain = "Stabilité", Reboot = true, Risk = Risk.Moyen,
                Edits = [Dword(RegRoot.HKLM, @"SYSTEM\CurrentControlSet\Control\Session Manager\Power", "HiberbootEnabled", 0)],
            },
            new RegistryTweak
            {
                Id = "sticky_keys_off", Group = "Périphériques", Title = "Couper les raccourcis d'accessibilité (Maj x5)",
                Why = "Appuyer cinq fois sur Maj en partie n'ouvre plus la fenêtre des touches rémanentes, qui fait sortir du plein écran. Ces aides restent activables dans les paramètres.",
                Gain = "Plus de sortie de jeu par erreur", Recommended = true, Reboot = true,
                Edits =
                [
                    Str(RegRoot.HKCU, @"Control Panel\Accessibility\StickyKeys", "Flags", "506"),
                    Str(RegRoot.HKCU, @"Control Panel\Accessibility\ToggleKeys", "Flags", "58"),
                    Str(RegRoot.HKCU, @"Control Panel\Accessibility\Keyboard Response", "Flags", "122"),
                ],
            },
            new RegistryTweak
            {
                Id = "power_throttling_off", Group = "Performance", Title = "Couper le bridage des applis en arrière-plan",
                Why = "Windows ralentit ce qui n'est pas au premier plan pour économiser l'énergie. Utile si OBS, Discord ou un enregistreur tourne pendant que tu joues. Sur portable, la batterie dure moins.",
                Gain = "Stream et enregistrement plus stables", Reboot = true, Risk = Risk.Moyen,
                Edits = [Dword(RegRoot.HKLM, @"SYSTEM\CurrentControlSet\Control\Power\PowerThrottling", "PowerThrottlingOff", 1)],
            },
            new RegistryTweak
            {
                Id = "mmcss_games", Group = "Performance", Title = "Priorité multimédia « Jeux » relevée",
                Why = "Relève la priorité que Windows donne aux jeux inscrits à son planificateur multimédia (MMCSS). Beaucoup de jeux ne s'y inscrivent pas : effet souvent nul, à mesurer.",
                Gain = "0 à 2 %", Risk = Risk.Moyen,
                Edits =
                [
                    Dword(RegRoot.HKLM, $@"{Multimedia}\Tasks\Games", "GPU Priority", 8),
                    Dword(RegRoot.HKLM, $@"{Multimedia}\Tasks\Games", "Priority", 6),
                    Str(RegRoot.HKLM, $@"{Multimedia}\Tasks\Games", "Scheduling Category", "High"),
                    Str(RegRoot.HKLM, $@"{Multimedia}\Tasks\Games", "SFIO Priority", "High"),
                ],
            },
            new RegistryTweak
            {
                Id = "net_throttling_off", Group = "Performance", Title = "Couper le bridage réseau multimédia",
                Why = "Windows limite le réseau quand un son ou une vidéo joue, pour les protéger des coupures. Le couper aide surtout si tu streames ou écoutes de la musique en jouant. Gain réel faible.",
                Gain = "Minime", Reboot = true, Risk = Risk.Moyen,
                Edits = [Dword(RegRoot.HKLM, Multimedia, "NetworkThrottlingIndex", unchecked((int)0xFFFFFFFF)), Dword(RegRoot.HKLM, Multimedia, "SystemResponsiveness", 10)],
            },
        ]);
        return list;
    }

    /// <summary>Popular tweaks left out on purpose, with the reason: what paid optimizers sell and this app refuses.</summary>
    public static readonly (string Title, string Why)[] Myths =
    [
        ("Nettoyeurs de RAM", "Vider la mémoire en boucle oblige Windows à tout recharger : plus de saccades, pas moins. La mémoire libre ne fait pas de FPS."),
        ("Résolution du minuteur forcée", "Depuis Windows 10 version 2004, chaque appli a la sienne : la forcer depuis un outil ne change rien pour le jeu, et vide la batterie des portables."),
        ("Désactiver Defender ou l'intégrité de la mémoire", "Quelques FPS contre la sécurité du PC, et les anti-triche comme Vanguard peuvent refuser de démarrer."),
        ("« Boosters de ping » et DNS magiques", "Le DNS ne sert qu'à se connecter : en partie, le ping dépend de la distance et de ta ligne."),
        ("Supprimer des services Windows au hasard", "Le gain est invisible et le risque réel : mises à jour cassées, Wi-Fi ou son qui ne revient plus."),
    ];

    /// <summary>Video settings of Fortnite, written in its own file while the game is closed. Reflex and replays are not in it: those stay in game.</summary>
    public static List<Tweak> Fortnite(FortniteConfig config, int screenHz, string gameProcess = FortniteFiles.ProcessName)
    {
        if (!config.Found) return [];
        const string main = FortniteFiles.MainSection;
        const string sg = FortniteFiles.Scalability;
        const string rhi = FortniteFiles.RhiSection;
        IniTweak Make(string id, string title, string why, string gain, bool recommended, params IniEdit[] edits) => new()
        {
            Id = id, Group = "Fortnite", Title = title, Why = why + " Jeu fermé, actif au prochain lancement.",
            Gain = gain, Recommended = recommended, File = config.File, GameProcess = gameProcess, Edits = edits,
        };

        var list = new List<Tweak>
        {
            Make("fn_performance_mode", "Mode de rendu Performance",
                "Le rendu le plus léger de Fortnite, celui des joueurs compétitifs : graphismes simplifiés, beaucoup moins de travail pour le CPU et le GPU.",
                "Le plus gros gain de FPS du jeu", true,
                new(rhi, "PreferredRHI", "dx11"), new(rhi, "PreferredFeatureLevel", "es31")),
        };
        if (screenHz >= 60)
            list.Add(Make("fn_fps_cap", $"Limite de FPS à {screenHz}",
                $"Calée sur ton écran {screenHz} Hz : des images plus régulières et un PC moins chaud qu'en illimité, pour la même fluidité affichée. Avec Reflex, la latence reste basse.",
                "FPS plus stables", screenHz >= 144,
                new IniEdit(main, "FrameRateLimit", $"{screenHz}.000000")));
        list.Add(Make("fn_fullscreen", "Plein écran exclusif",
            "Le jeu prend l'écran pour lui seul au lieu de passer par le bureau Windows : moins de latence qu'en fenêtré plein écran.",
            "Latence plus basse", true,
            new(main, "PreferredFullscreenMode", "0"), new(main, "LastConfirmedFullscreenMode", "0")));
        list.Add(Make("fn_vsync_off", "Couper la V-Sync",
            "La synchronisation verticale ajoute plusieurs images de latence. La limite de FPS fait mieux.",
            "Latence plus basse", true,
            new IniEdit(main, "bUseVSync", "False")));
        list.Add(Make("fn_light_effects", "Ombres, effets et herbe au minimum",
            "Ombres, post-traitement, effets et végétation au plus bas, herbe et flou de mouvement cachés. Rien d'utile pour viser, et ça soulage le PC dans les fights.",
            "Plus de FPS en combat", true,
            new(sg, "sg.ShadowQuality", "0"), new(sg, "sg.PostProcessQuality", "0"), new(sg, "sg.EffectsQuality", "0"),
            new(sg, "sg.FoliageQuality", "0"), new(main, "bShowGrass", "False"), new(main, "bMotionBlur", "False")));
        return list;
    }

    private static readonly (string Name, string Label, string Why, bool Suggest)[] ServiceCandidates =
    [
        ("HTTPDebuggerPro", "HTTP Debugger Pro", "Intercepte le trafic web en permanence. Inutile en jeu.", true),
        ("nlsvc", "NetLimiter", "Filtre tout le réseau via un pilote. À relancer seulement quand tu t'en sers.", true),
        ("Red Giant Service", "Red Giant", "Service de licence de plugins vidéo.", true),
        ("AdobeUpdateService", "Adobe Update", "Mises à jour Adobe, inutile en continu.", true),
        ("AGMService", "Adobe Genuine Monitor", "Vérification de licence Adobe.", true),
        ("Apple Mobile Device Service", "Apple Mobile Device", "Démarre à la demande quand un iPhone est branché.", true),
        ("CortexLauncherService", "Razer Cortex", "Lanceur et « booster » Razer, redondant avec cette app.", true),
        ("Razer Game Manager Service 3", "Razer Game Manager", "Détection de jeux Razer.", true),
        ("LGHUBUpdaterService", "Logitech G HUB Updater", "Mises à jour G HUB, pas le pilote de souris.", true),
        ("McAfee WebAdvisor", "McAfee WebAdvisor", "Extension préinstallée, Defender reste ta protection.", true),
        ("SysMain", "SysMain (Superfetch)", "Pré-chargement inutile sur SSD NVMe.", true),
        ("DiagTrack", "Télémétrie Windows", "Envoi de données de diagnostic en fond.", true),
        ("AnyDesk", "AnyDesk", "Accès distant. À garder en auto si tu t'en sers pour joindre ce PC à distance.", false),
        ("MullvadVPN", "Mullvad VPN", "À garder en auto si tu l'utilises tous les jours.", false),
        ("RzActionSvc", "Razer Central", "Requis par certains périphériques Razer.", false),
        ("LightingService", "ASUS Aura", "Éclairage RGB. Coupe-le si tu ne changes jamais les couleurs.", false),
        ("WSearch", "Indexation Windows", "Baisse l'activité disque, mais la recherche de fichiers devient lente.", false),
        ("Spooler", "Spouleur d'impression", "Inutile sans imprimante. Revient à la demande.", false),
    ];

    private static readonly Regex TaskSuggest = new("adobe|brave|platformexperience|googleuserpeh|megasync|firefox default|razercortex", RegexOptions.IgnoreCase);

    // Hardware control, audio and shell helpers break visibly when disabled, so they are never listed.
    private static readonly Regex TaskHidden = new(
        "asus|armoury|rtkaud|realtek|createexplorershell|riot|vanguard|epic|easyanticheat|nvidia|nvdriver|nvprofile|nvnode|nvbattery|nvtm|intel|amd|radeon|msi|dragon ?center|lenovo|legion|vantage|omen|\\bhp\\b|dell|alienware|acer|predator|logi|corsair|icue",
        RegexOptions.IgnoreCase);

    public static List<Tweak> Tasks(ISystemApi s)
    {
        const string query = "Get-ScheduledTask | Where-Object { $_.TaskPath -notlike '\\Microsoft\\*' } | Select-Object TaskPath,TaskName,@{n='State';e={[string]$_.State}} | ConvertTo-Json -Compress";
        return ParseTasks(s.Run("powershell", CommandTweak.Ps(query)).Output);
    }

    public static List<Tweak> ParseTasks(string json)
    {
        var list = new List<Tweak>();
        if (json.Trim().Length == 0) return list;
        JsonElement root;
        try
        {
            root = JsonDocument.Parse(json).RootElement;
        }
        catch (JsonException)
        {
            return list;
        }
        var items = root.ValueKind == JsonValueKind.Array ? root.EnumerateArray().ToList() : [root];
        foreach (var item in items)
        {
            var path = item.GetProperty("TaskPath").GetString() ?? "";
            var name = item.GetProperty("TaskName").GetString() ?? "";
            if (TaskHidden.IsMatch(path + name)) continue;
            list.Add(new ScheduledTaskTweak
            {
                Id = $"task_{path}{name}", Group = "Tâches", Title = ShortTaskName(name),
                Why = "Se lance toute seule en arrière-plan. Couper ne désinstalle rien.",
                Gain = "Moins d'activité en fond", TaskPath = path, TaskName = name,
                Recommended = TaskSuggest.IsMatch(path + name),
                Disabled = item.GetProperty("State").GetString() == "Disabled",
            });
        }
        return list;
    }

    /// <summary>Drops the SID and GUID suffixes that make task names unreadable.</summary>
    private static string ShortTaskName(string name) =>
        Regex.Replace(name, @"(User)?S-1-5-[\d-]+.*$|[_ ]?\{[0-9A-Fa-f-]+\}.*$", "").Trim();

    public static List<Tweak> Network(NetInfo? net, string? valorantExe, string? fortniteExe = null, IEnumerable<GameInfo>? library = null)
    {
        var list = new List<Tweak>();
        if (net is null) return list;

        AdapterTweak? Adapter(string id, string title, string why, string gain, bool recommended, Risk risk, params (string Keyword, string Value)[] wanted)
        {
            var values = wanted.Where(v => net.Properties.Contains(v.Keyword)).ToList();
            if (net.ClassKey.Length == 0 || values.Count == 0) return null;
            return new AdapterTweak
            {
                Id = id, Group = "Carte réseau", Title = title, Why = why + " Coupe le réseau 5 s : pas pendant une partie.",
                Gain = gain, Recommended = recommended, Risk = risk,
                AdapterName = net.Name, KeyPath = net.ClassKey, Values = values,
            };
        }

        AdapterTweak?[] adapter =
        [
            Adapter("net_power_save", "Couper les économies d'énergie réseau",
                "La carte peut somnoler ou réduire sa vitesse entre deux paquets (EEE, Ethernet vert, mode économie).",
                "Latence plus stable", true, Risk.Sur,
                ("*EEE", "0"), ("EnableGreenEthernet", "0"), ("PowerSavingMode", "0"), ("GigaLite", "0")),
            Adapter("net_interrupt_mod", "Couper la modération d'interruptions",
                "La carte traite chaque paquet tout de suite au lieu de les grouper. Un peu plus de CPU.",
                "Moins de 1 ms", false, Risk.Moyen, ("*InterruptModeration", "0")),
            Adapter("net_flow_control", "Couper le contrôle de flux",
                "La carte n'obéit plus aux demandes de pause de la box. Effet souvent nul.",
                "0 à 1 ms", false, Risk.Moyen, ("*FlowControl", "0")),
        ];
        list.AddRange(adapter.OfType<AdapterTweak>());

        foreach (var (key, label, paths, qos, _) in Games(valorantExe, fortniteExe, library))
        {
            if (!qos) continue;
            var exe = Path.GetFileName(paths[0]);
            // Policy name from 1.0 kept for Valorant, so an existing policy is still found and removed.
            var policy = key == "valorant" ? "FpsForgeValorant" : $"Shanksito{char.ToUpperInvariant(key[0])}{key[1..]}";
            list.Add(new CommandTweak
            {
                Id = $"net_qos_{key}", Group = "Priorité", Title = $"Marquer le trafic {label} comme prioritaire",
                Why = "Pose une étiquette DSCP sur les paquets du jeu. Ça n'aide que si ta box applique la QoS, et les opérateurs l'ignorent au-delà.",
                Gain = "Seulement si la box gère la QoS", Risk = Risk.Moyen,
                Detect = $"if (Get-NetQosPolicy -Name {policy} -ErrorAction SilentlyContinue) {{ 'YES' }} else {{ 'NO' }}",
                Enable = $"New-NetQosPolicy -Name {policy} -AppPathNameMatchCondition '{exe}' -DSCPAction 46 -NetworkProfile All -ErrorAction Stop | Out-Null",
                Disable = $"Remove-NetQosPolicy -Name {policy} -Confirm:$false",
            });
        }

        if (net.Guid.Length > 0)
        {
            var path = $@"SYSTEM\CurrentControlSet\Services\Tcpip\Parameters\Interfaces\{net.Guid}";
            list.Add(new RegistryTweak
            {
                Id = "net_nagle_off", Group = "Priorité", Title = "Couper l'algorithme de Nagle",
                Why = "Tweak célèbre, mais il ne touche que le TCP. Valorant et Fortnite jouent en UDP : aucun effet sur le ping en partie, seulement les menus.",
                Gain = "0 en partie", Reboot = true, Risk = Risk.Moyen,
                Edits = [Dword(RegRoot.HKLM, path, "TcpAckFrequency", 1), Dword(RegRoot.HKLM, path, "TCPNoDelay", 1)],
            });
        }
        return list;
    }

    public static List<Tweak> Services(ISystemApi s)
    {
        var list = new List<Tweak>();
        foreach (var (name, label, why, suggest) in ServiceCandidates)
        {
            var tweak = new ServiceTweak(name)
            {
                Id = "svc_" + name, Group = "Services", Title = label, Why = why,
                Gain = "RAM et CPU en fond", Recommended = suggest,
            };
            if (tweak.Exists(s)) list.Add(tweak);
        }
        return list;
    }

    private static readonly Regex SuggestDisable = new(
        "overwolf|medal|razer|cortex|epic|eadm|steam|lunar|roblox|docker|voicemod|voice\\.ai|discord|lghub|steelseries|megasync|brave|onenote|netlimiter|adobe|ccxprocess",
        RegexOptions.IgnoreCase);

    private static readonly Regex NeverDisable = new("securityhealth|vanguard|vgtray|easyanticheat", RegexOptions.IgnoreCase);

    private const string Approved = @"Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved";
    private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string RunKey32 = @"Software\WOW6432Node\Microsoft\Windows\CurrentVersion\Run";

    public static List<Tweak> Startup(ISystemApi s)
    {
        var list = new List<Tweak>();

        void AddRun(RegRoot root, string runPath, string approvedSub)
        {
            foreach (var name in s.RegNames(root, runPath))
            {
                var command = Convert.ToString(s.RegGet(root, runPath, name)) ?? "";
                list.Add(StartupEntry(root, approvedSub, name, name, command));
            }
        }

        AddRun(RegRoot.HKCU, RunKey, "Run");
        AddRun(RegRoot.HKLM, RunKey, "Run");
        AddRun(RegRoot.HKLM, RunKey32, "Run32");
        AddFolder(list, RegRoot.HKCU, Environment.GetFolderPath(Environment.SpecialFolder.Startup));
        AddFolder(list, RegRoot.HKLM, Environment.GetFolderPath(Environment.SpecialFolder.CommonStartup));
        return list.OrderBy(t => t.Title, StringComparer.OrdinalIgnoreCase).ToList();
    }

    private static void AddFolder(List<Tweak> list, RegRoot root, string folder)
    {
        if (!Directory.Exists(folder)) return;
        foreach (var file in Directory.GetFiles(folder))
        {
            var name = Path.GetFileName(file);
            if (name.Equals("desktop.ini", StringComparison.OrdinalIgnoreCase)) continue;
            list.Add(StartupEntry(root, "StartupFolder", name, Path.GetFileNameWithoutExtension(file), file));
        }
    }

    private static StartupTweak StartupEntry(RegRoot root, string approvedSub, string valueName, string title, string command)
    {
        var locked = NeverDisable.IsMatch(valueName) || NeverDisable.IsMatch(command);
        return new StartupTweak
        {
            Id = $"startup_{root}_{approvedSub}_{valueName}",
            Group = "Démarrage",
            Title = title,
            Why = locked ? "Verrouillé : sécurité Windows ou anti-triche." : command,
            ApprovedRoot = root,
            ApprovedPath = $@"{Approved}\{approvedSub}",
            ValueName = valueName,
            Command = command,
            Locked = locked,
            Recommended = !locked && (SuggestDisable.IsMatch(valueName) || SuggestDisable.IsMatch(command)),
        };
    }
}
