param(
    [string]$DuckGameDir = "",
    [string]$InstallDir = "",
    [switch]$SkipInstall
)

$ErrorActionPreference = "Stop"

$projDir = Split-Path -Parent $MyInvocation.MyCommand.Path
$fxDir   = "C:\Windows\Microsoft.NET\Framework\v4.0.30319"
$xnaGac  = "C:\Windows\Microsoft.NET\assembly\GAC_32"
$outDir  = Join-Path $projDir "bin"

# Auto-detect Duck Game installation directory if -DuckGameDir was not provided
if ([string]::IsNullOrWhiteSpace($DuckGameDir)) {
    $candidates = @(
        "E:\SteamLibrary\steamapps\common\Duck Game",
        "D:\SteamLibrary\steamapps\common\Duck Game",
        "C:\Program Files (x86)\Steam\steamapps\common\Duck Game",
        "C:\Program Files\Steam\steamapps\common\Duck Game",
        "F:\SteamLibrary\steamapps\common\Duck Game"
    )
    $steamReg = Get-ItemProperty -Path "HKCU:\Software\Valve\Steam" -ErrorAction SilentlyContinue
    if ($steamReg -and $steamReg.SteamPath) {
        $candidates = @((Join-Path $steamReg.SteamPath "steamapps\common\Duck Game")) + $candidates
    }
    foreach ($c in $candidates) {
        if (Test-Path (Join-Path $c "DuckGame.exe")) {
            $DuckGameDir = $c
            break
        }
    }
}

if ([string]::IsNullOrWhiteSpace($DuckGameDir) -or -not (Test-Path (Join-Path $DuckGameDir "DuckGame.exe"))) {
    throw "DuckGame.exe not found. Specify the path with: .\build.ps1 -DuckGameDir 'C:\Path\To\Duck Game'"
}

# Locate Roslyn csc.dll inside the installed .NET SDK
$roslynCsc = Get-ChildItem "C:\Program Files\dotnet\sdk\*\Roslyn\bincore\csc.dll" -ErrorAction SilentlyContinue |
    Sort-Object FullName -Descending | Select-Object -First 1 -ExpandProperty FullName
if (-not $roslynCsc) {
    throw "Roslyn csc.dll not found under 'C:\Program Files\dotnet\sdk'. Please install the .NET SDK."
}

New-Item -ItemType Directory -Force -Path $outDir | Out-Null

$xnaFramework = Join-Path $xnaGac "Microsoft.Xna.Framework\v4.0_4.0.0.0__842cf8be1de50553\Microsoft.Xna.Framework.dll"
$xnaGame      = Join-Path $xnaGac "Microsoft.Xna.Framework.Game\v4.0_4.0.0.0__842cf8be1de50553\Microsoft.Xna.Framework.Game.dll"
$xnaGraphics  = Join-Path $xnaGac "Microsoft.Xna.Framework.Graphics\v4.0_4.0.0.0__842cf8be1de50553\Microsoft.Xna.Framework.Graphics.dll"
$dgExe        = Join-Path $DuckGameDir "DuckGame.exe"
$harmonyDll   = Join-Path $DuckGameDir "0Harmony.dll"

if (-not (Test-Path $harmonyDll)) {
    $localHarmony = Join-Path $projDir "0Harmony.dll"
    if (Test-Path $localHarmony) { $harmonyDll = $localHarmony }
    else { throw "0Harmony.dll not found in '$DuckGameDir' or '$projDir'." }
}

$outDll = Join-Path $outDir "UnlockFPS.dll"

$sources = @(
    (Join-Path $projDir "Properties\AssemblyInfo.cs"),
    (Join-Path $projDir "FPSConfig.cs"),
    (Join-Path $projDir "FrameClock.cs"),
    (Join-Path $projDir "InterpolationManager.cs"),
    (Join-Path $projDir "FPSMenuUI.cs"),
    (Join-Path $projDir "LoopPatches.cs"),
    (Join-Path $projDir "DrawSideEffectPatches.cs"),
    (Join-Path $projDir "HarmonyBootstrap.cs"),
    (Join-Path $projDir "UnlockFPSMod.cs")
)

$argsList = @(
    $roslynCsc,
    "/nologo",
    "/nostdlib+",
    "/langversion:7.3",
    "/target:library",
    "/platform:x86",
    "/optimize+",
    "/out:$outDll",
    "/resource:$harmonyDll,UnlockFPS.Libs.0Harmony.dll",
    "/r:$fxDir\mscorlib.dll",
    "/r:$fxDir\System.dll",
    "/r:$fxDir\System.Core.dll",
    "/r:$dgExe",
    "/r:$harmonyDll",
    "/r:$xnaFramework",
    "/r:$xnaGame",
    "/r:$xnaGraphics"
) + $sources

Write-Host "Building self-contained UnlockFPS.dll (with embedded 0Harmony.dll) against '$dgExe'..."
& dotnet @argsList
if ($LASTEXITCODE -ne 0) {
    throw "Roslyn csc.dll compilation failed (exit code $LASTEXITCODE)"
}

Write-Host "Build succeeded: $outDll"

if ($SkipInstall) {
    return
}

# Auto-detect user Duck Game Mods directory if -InstallDir was not provided
if ([string]::IsNullOrWhiteSpace($InstallDir)) {
    $roots = @(
        (Join-Path $env:APPDATA "DuckGame"),
        (Join-Path $env:USERPROFILE "Documents\DuckGame")
    )
    foreach ($root in $roots) {
        if (-not (Test-Path $root)) { continue }
        $steamFolder = Get-ChildItem $root -Directory -ErrorAction SilentlyContinue |
            Where-Object { $_.Name -match '^\d{17}$' } | Select-Object -First 1
        if ($steamFolder) {
            $InstallDir = Join-Path $steamFolder.FullName "Mods\UnlockFPS"
            break
        }
        $globalMods = Join-Path $root "Mods"
        if (Test-Path $globalMods) {
            $InstallDir = Join-Path $globalMods "UnlockFPS"
            break
        }
    }
}

if ([string]::IsNullOrWhiteSpace($InstallDir)) {
    Write-Warning "Could not auto-detect Duck Game Mods directory. Pass -InstallDir to install."
    return
}

New-Item -ItemType Directory -Force -Path $InstallDir | Out-Null
Copy-Item -Force $outDll (Join-Path $InstallDir "UnlockFPS.dll")
Copy-Item -Force (Join-Path $projDir "mod.conf") (Join-Path $InstallDir "mod.conf")
Copy-Item -Force (Join-Path $projDir "README.txt") (Join-Path $InstallDir "README.txt")

# Copy Steam Workshop / Mod Manager artwork (content/preview.png & content/screenshot.png)
$srcContent = Join-Path $projDir "content"
if (Test-Path $srcContent) {
    $dstContent = Join-Path $InstallDir "content"
    New-Item -ItemType Directory -Force -Path $dstContent | Out-Null
    Copy-Item -Force (Join-Path $srcContent "*.png") $dstContent -ErrorAction SilentlyContinue
}

# Clean up any legacy in-folder fps_config.ini so Steam Workshop UPLOAD stays spotless
$legacyIni = Join-Path $InstallDir "fps_config.ini"
if (Test-Path $legacyIni) {
    Remove-Item -Force $legacyIni -ErrorAction SilentlyContinue
}

Write-Host "Installed to: $InstallDir"
