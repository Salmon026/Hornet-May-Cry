<#
.SYNOPSIS
Build CrestsEvolve and optionally deploy the DLL to the Silksong BepInEx plugins folder.

.DESCRIPTION
Per the project skill, builds are NOT run automatically during development.
Run this script only when the user asks to build or launch the game.
If -GamePath is omitted, the script probes common Steam library locations.
If no game install is found, the script fails instead of producing an unusable DLL.
With -RunGame the script also backs up the old log, starts the game and tails the log.
#>
param(
    [string]$GamePath = "",
    [ValidateSet("Debug", "Release")]
    [string]$Configuration = "Debug",
    [switch]$SkipCopy,
    [switch]$RunGame
)

$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $PSScriptRoot
$csproj = Join-Path $root "src\CrestsEvolve\CrestsEvolve.csproj"
$dll = Join-Path $root "src\CrestsEvolve\bin\$Configuration\netstandard2.1\CrestsEvolve.dll"

if (-not $GamePath) {
    $GamePath = $env:SILKSONG_PATH
}
if (-not $GamePath) {
    $candidates = @(
        "C:\Program Files (x86)\Steam\steamapps\common\Hollow Knight Silksong",
        "D:\SteamLibrary\steamapps\common\Hollow Knight Silksong",
        "E:\SteamLibrary\steamapps\common\Hollow Knight Silksong"
    )
    $GamePath = $candidates | Where-Object { Test-Path (Join-Path $_ "BepInEx\plugins") } | Select-Object -First 1
}

$managedDll = Join-Path $GamePath "Hollow Knight Silksong_Data\Managed\Assembly-CSharp.dll"
if (-not $GamePath -or -not (Test-Path -LiteralPath $managedDll)) {
    throw "Silksong game not found. Pass -GamePath <Silksong install dir> (requires $managedDll)."
}

Write-Host "==> dotnet build ($Configuration) with game reference: $managedDll"
dotnet build $csproj -c $Configuration "-p:SilksongPath=$GamePath"
if ($LASTEXITCODE -ne 0) {
    throw "Build failed with exit code $LASTEXITCODE"
}

if ($SkipCopy) {
    Write-Host "DLL built: $dll (deploy skipped)"
    exit 0
}

$pluginDir = Join-Path $GamePath "BepInEx\plugins\CrestsEvolve"
New-Item -ItemType Directory -Force -Path $pluginDir | Out-Null
Copy-Item -LiteralPath $dll -Destination (Join-Path $pluginDir "CrestsEvolve.dll") -Force
Get-ChildItem (Join-Path $root "config") -Filter "*.json" | ForEach-Object {
    Copy-Item -LiteralPath $_.FullName -Destination (Join-Path $pluginDir $_.Name) -Force
}

# Remove the previous System.Text.Json deployment: System.Text.Json 8.x fails on
# this game's Mono runtime and pollutes the type domain (breaks UnityConverters).
$staleRuntimeDependencies = @(
    "System.Text.Json.dll",
    "System.Text.Encodings.Web.dll",
    "System.Memory.dll",
    "System.Buffers.dll",
    "System.Numerics.Vectors.dll",
    "System.Runtime.CompilerServices.Unsafe.dll",
    "System.Threading.Tasks.Extensions.dll",
    "Microsoft.Bcl.AsyncInterfaces.dll"
)
foreach ($dependency in $staleRuntimeDependencies) {
    $dependencyPath = Join-Path $pluginDir $dependency
    if (Test-Path -LiteralPath $dependencyPath) {
        Remove-Item -LiteralPath $dependencyPath -Force
        Write-Host "Removed stale runtime dependency: $dependency"
    }
}

# The plugin reads bindings from BepInEx\config\CrestsEvolve at runtime; the
# plugin-dir copy is kept for humans/VS. Deploy to both.
$configDir = Join-Path $GamePath "BepInEx\config\CrestsEvolve"
New-Item -ItemType Directory -Force -Path $configDir | Out-Null
$bindingsSource = Join-Path $root "config\game-bindings.json"
if (Test-Path -LiteralPath $bindingsSource) {
    Copy-Item -LiteralPath $bindingsSource -Destination (Join-Path $configDir "game-bindings.json") -Force
    Write-Host "Deployed bindings to runtime config: $configDir\game-bindings.json"
}

# Status icon textures: copy the Reaper strong/sub-blade assets as 9.png / 11.png.
$textureDir = Join-Path $pluginDir "Textures"
New-Item -ItemType Directory -Force -Path $textureDir | Out-Null
$texturePairs = @(
    @{ Source = "9-128px-Press_the_Attack_rune.png"; Target = "9.png" },
    @{ Source = "10-128px-Fleet_Footwork_rune.png"; Target = "10.png" },
    @{ Source = "11-128px-Hail_of_Blades_rune.png"; Target = "11.png" },
    @{ Source = "Fury_of_the_Fallen.png"; Target = "Fury_of_the_Fallen.png" },
    @{ Source = "Void_Heart.png"; Target = "Void_Heart.png" },
    @{ Source = "Hiveblood.png"; Target = "Hiveblood.png" },
    @{ Source = "Kingsoul.png"; Target = "Kingsoul.png" },
    @{ Source = "Weaversong.png"; Target = "Weaversong.png" },
    @{ Source = "16-128px-Predator_rune~1.png"; Target = "16.png" },
    @{ Source = "17-128px-Phase_Rush_rune.png"; Target = "17.png" },
    @{ Source = "12-128px-Aftershock_rune.png"; Target = "12.png" },
    @{ Source = "19-240px-Runes_Reforged.png"; Target = "19.png" }
)
foreach ($pair in $texturePairs) {
    $source = Join-Path (Join-Path $root "assets") $pair.Source
    if (Test-Path -LiteralPath $source) {
        Copy-Item -LiteralPath $source -Destination (Join-Path $textureDir $pair.Target) -Force
        Write-Host "Deployed texture: $($pair.Target)"
    } else {
        Write-Host "WARNING: missing texture source $source; $($pair.Target) not deployed."
    }
}

# Localization files (I18N optional; runtime fallback also serves IoniaDesc).
$languageDir = Join-Path $pluginDir "languages"
New-Item -ItemType Directory -Force -Path $languageDir | Out-Null
Get-ChildItem (Join-Path $root "languages") -Filter "*.json" | ForEach-Object {
    Copy-Item -LiteralPath $_.FullName -Destination (Join-Path $languageDir $_.Name) -Force
    Write-Host "Deployed language: $($_.Name)"
}

Write-Host "Deployed to: $pluginDir"

if ($RunGame) {
    $gameExe = Join-Path $GamePath "Hollow Knight Silksong.exe"
    if (-not (Test-Path -LiteralPath $gameExe)) {
        throw "Game executable not found: $gameExe"
    }
    $log = Join-Path $GamePath "BepInEx\LogOutput.log"
    if (Test-Path -LiteralPath $log) {
        $backup = "$log.backup-$(Get-Date -Format yyyyMMdd-HHmmss)"
        Move-Item -LiteralPath $log -Destination $backup
        Write-Host "Old log backed up to: $backup"
    }
    Write-Host "==> Starting game: $gameExe"
    Start-Process -FilePath $gameExe
    Write-Host "==> Waiting for log: $log"
    $waited = 0
    while (-not (Test-Path -LiteralPath $log) -and $waited -lt 60) {
        Start-Sleep -Seconds 1
        $waited++
    }
    Write-Host "==> Tailing log (Ctrl+C to stop)"
    Get-Content -LiteralPath $log -Tail 50 -Wait
}
