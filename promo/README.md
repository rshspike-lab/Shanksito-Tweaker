# Pubs Shanksito Tweaker

Deux montages en motion design, générés par code :

- `shanksito-tiktok.mp4` : 1080x1920, environ 25 s, pour TikTok, Reels et Shorts
- `shanksito-youtube.mp4` : 1920x1080, environ 46 s, pour YouTube

Chaque image est dessinée par WPF (mêmes polices et couleurs que l'app) et envoyée à ffmpeg.
La musique est une composition originale à 128 BPM, synthétisée par `Synth.cs` (kick, basse, nappes, arpège, montées, impacts) : aucun sample, aucun droit à payer.

## Refaire les vidéos

```powershell
.\make.ps1 -Ffmpeg "C:\chemin\vers\ffmpeg.exe"
```

Le script prend des captures nettes de l'app (`--shot dossier 2`), télécharge les logos s'ils manquent, puis rend les deux vidéos dans `out\`.
Ajoute `-Stills "1.2,12.6"` pour sortir quelques images PNG à relire sans tout encoder.

`assets\` (captures de ce PC, logos) et `out\` restent hors de git.

## Logos des jeux

Les logos viennent de Wikimedia (rendus PNG des fichiers SVG). Ce sont des marques de Riot Games, Epic Games, Mojang/Microsoft, Roblox, Valve, Psyonix et Electronic Arts.
Leurs règles interdisent en général l'usage de leurs logos dans la pub d'un outil tiers : une plainte peut faire retirer la vidéo, et le logo peut laisser croire à un partenariat.
Shanksito Tweaker n'est affilié à aucun de ces éditeurs : c'est à toi de juger le risque avant de publier.

## Structure

- `Program.cs` : rendu image par image, envoi à ffmpeg, mode images fixes, chargement des captures et des logos
- `Gfx.cs` : courbes d'animation, texte, formes, halos, logo de l'app, interrupteur
- `Synth.cs` : musique et bruitages
- `TikTokAd.cs`, `YouTubeAd.cs` : les deux montages, calés sur le tempo
