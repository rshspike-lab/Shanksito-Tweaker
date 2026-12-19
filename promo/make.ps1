# Renders the two Shanksito Tweaker promo videos into promo\out (TikTok 1080x1920 and YouTube 1920x1080, 60 fps).
# Needs the .NET 9 SDK and ffmpeg with libx264. Heavy work runs below normal priority.
#   .\make.ps1 -Ffmpeg "C:\path\to\ffmpeg.exe"                 # both videos
#   .\make.ps1 -Ffmpeg "C:\path\to\ffmpeg.exe" -Which tiktok   # one only
#   .\make.ps1 -Ffmpeg ffmpeg -Stills "1.2,12.6,24"            # review frames as PNG, no encoding
param(
    [string]$Ffmpeg = "ffmpeg",
    [ValidateSet("all", "tiktok", "youtube")][string]$Which = "all",
    [string]$Stills = ""
)
$ErrorActionPreference = "Stop"
$root = Split-Path $PSScriptRoot
$assets = Join-Path $PSScriptRoot "assets"
$out = Join-Path $PSScriptRoot "out"
New-Item -ItemType Directory -Force $out, "$assets\logos" | Out-Null

function Invoke-Low([string]$exe, [string[]]$arguments) {
    $p = Start-Process $exe -ArgumentList $arguments -PassThru -NoNewWindow
    try { $p.PriorityClass = 'BelowNormal' } catch { }
    $p.WaitForExit()
    if ($p.ExitCode -ne 0) { throw "$exe exited with $($p.ExitCode)" }
}

# 1. Sharp stills of the app (2x), taken on this PC. They stay out of git.
if (-not (Test-Path "$assets\shots\games.png")) {
    Invoke-Low "dotnet" @("build", "`"$root\ShanksitoTweaker.csproj`"", "-c", "Release", "-nologo", "-v", "q")
    Invoke-Low "$root\bin\Release\net9.0-windows\win-x64\ShanksitoTweaker.exe" @("--shot", "`"$assets\shots`"", "2")
}

# 2. Game logos, PNG renders from Wikimedia. Trademarks of their publishers: see README.md.
$logos = [ordered]@{
    valorant     = "https://upload.wikimedia.org/wikipedia/commons/thumb/f/fc/Valorant_logo_-_pink_color_version.svg/1280px-Valorant_logo_-_pink_color_version.svg.png"
    fortnite     = "https://upload.wikimedia.org/wikipedia/commons/thumb/0/06/Fortnite_logo_padded.svg/1280px-Fortnite_logo_padded.svg.png"
    minecraft    = "https://upload.wikimedia.org/wikipedia/commons/thumb/c/cb/Minecraft_Logo-en.svg/1280px-Minecraft_Logo-en.svg.png"
    roblox2      = "https://upload.wikimedia.org/wikipedia/commons/thumb/8/80/Roblox_Logo_Black.svg/1280px-Roblox_Logo_Black.svg.png"
    lol          = "https://upload.wikimedia.org/wikipedia/commons/thumb/d/d8/League_of_Legends_2019_vector.svg/1280px-League_of_Legends_2019_vector.svg.png"
    cs2          = "https://upload.wikimedia.org/wikipedia/commons/thumb/b/b8/Counter-Strike_2_logo.svg/1280px-Counter-Strike_2_logo.svg.png"
    rocketleague = "https://upload.wikimedia.org/wikipedia/commons/thumb/c/c3/Rocket_League_logo.svg/1280px-Rocket_League_logo.svg.png"
    apex         = "https://upload.wikimedia.org/wikipedia/commons/thumb/3/3e/Apex_Legends_logo.svg/1280px-Apex_Legends_logo.svg.png"
}
foreach ($name in $logos.Keys) {
    $file = "$assets\logos\$name.png"
    if (Test-Path $file) { continue }
    Invoke-WebRequest -Uri $logos[$name] -OutFile $file -Headers @{ "User-Agent" = "PromoLogoLookup/1.0 (generic client)" }
    Start-Sleep -Seconds 3   # Wikimedia rate-limits quick downloads
}

# 3. Render.
Invoke-Low "dotnet" @("build", "`"$PSScriptRoot\ShanksitoPromo.csproj`"", "-c", "Release", "-nologo", "-v", "q")
$promo = "$PSScriptRoot\bin\Release\net9.0-windows\ShanksitoPromo.exe"
$arguments = @("`"$assets`"", "`"$out`"", "`"$Ffmpeg`"", $Which)
if ($Stills) { $arguments += @("--stills", $Stills) }
Invoke-Low $promo $arguments
Get-ChildItem $out -Filter *.mp4 | Select-Object Name, @{ n = "Mo"; e = { [math]::Round($_.Length / 1MB, 1) } }
