# DuckGame UnlockFPS (`ClientMod`)

A self-contained Harmony 2 **ClientMod** for **Duck Game** (`v1.1 / DG 2020+`) that unlocks the frame rate beyond the stock 60 FPS cap while keeping physics and networking locked at **60 UPS**, with **smooth visual interpolation** and an **interactive `F3` overlay menu**.

## Features

- **Self-Contained & Steam Workshop Ready:** `0Harmony.dll` is embedded directly inside `UnlockFPS.dll` — subscribers do not need to install any external DLLs manually.
- **Fixed 60 UPS + Unlocked FPS:** Decouples `MonoMain.Update` (high-precision 60 Hz accumulator) from `MonoMain.Draw`, supporting **120 / 144 / 165 / 240 / 360 FPS or uncapped** frame rates, or **VSync** locked to your monitor's refresh rate.
- **Visual Interpolation + Sub-pixel Smoothing:** Smoothly interpolates dynamic entities (`Thing`), ducks, weapons, projectiles (`Bullet`), cameras (`Camera`/`FollowCam`), and `ParallaxBackground` zones, with teleport guards (portals, Warpgun, spawns, hidden network pools) and `Graphics.snap` adjustment.
- **Interactive In-Game Menu (`F3`):** Works on any screen (title, lobby, match, pause, arcade, editor) with **mouse or keyboard** (`Up`/`Down`, `Left`/`Right`, `Enter`, `F3`/`ESC`), featuring a live `UPS | FPS` meter and `ModHash` status indicator.
- **Vanilla Online Multiplayer Compatible:** Inherits `ClientMod` (`DisabledMod`), keeping `ModLoader.modHash == "nomods"` and never pausing the network session when opening the menu.
- **Duck Game Rebuilt (DGR) Safe:** Automatically detects Duck Game Rebuilt and disables itself cleanly to avoid patching conflicts.
- **Draw-Time Side-Effect Fixes:**
  - Keeps all `SpriteMap` animations running at true 60 Hz (`Graphics.frameFlipFlop`).
  - Prevents Highlights / Replays (`Recorder.currentRecording.NextFrame()`) from running fast or overflowing.
  - Isolates global RNG (`Rando.generator`) on interpolated sub-frames.
  - Preserves state across sub-frames in `Layer.Begin`, `ParallaxZone.RenderSprites`, `ContextBackgroundTile`, `ExplosionPart`, `HotnessAnimation`, `GameLevel`, `GameMode`, `Duck`, `Holster`, `ItemSpawner`, `TeamHat`, `TeamSelect2`, `PipeTileset`, `PineTree`, `ChaingunBullet`, `RockIntro`, `ConnectingScreen`, `JoinServer`, and `DisconnectFromGame`.

## Controls & Console Commands

| Key / Command | Action |
| :--- | :--- |
| **`F3`** | Open or close the **UnlockFPS** interactive menu |
| **`ESC`** | Close the menu when open |
| `fpsmenu` | Toggle the interactive menu from the DevConsole |
| `fpscap <0\|60..1000>` | Set FPS limit (`0` = uncapped, e.g. `fpscap 165`, `fpscap 240`, `fpscap 0`) |
| `fpsvsync` | Toggle `VSync` (sync to monitor refresh rate) |
| `fpsinterp` | Toggle visual interpolation |
| `fpssnap` | Toggle sub-pixel smoothing (`Graphics.snap`) |
| `fpsunlock` | Toggle the entire mod on/off live (returns to vanilla 60 FPS) |
| `fpsstatus` | Print current settings, `ModHash`, and config file path |

Settings are automatically saved to your persistent Duck Game `Options/unlockfps.ini` folder so Steam Workshop updates never reset your configuration.

## Building & Installing

### Requirements
- **Duck Game** (Steam, v1.1 / 2020+) with XNA Framework 4.0 installed on Windows.
- **`0Harmony.dll` (v2.x)** in your Duck Game directory (or placed next to this repository — embedded into `UnlockFPS.dll` at build time).
- **.NET SDK** (provides Roslyn `csc.dll`) + .NET Framework 4.x on Windows.

### Build & Auto-Install
```powershell
.\build.ps1
```
The build script automatically detects your Duck Game installation and your `Mods\UnlockFPS` folder (you can also pass `-DuckGameDir`, `-InstallDir`, or `-SkipInstall`).

## Project Structure

- `UnlockFPSMod.cs` — `ClientMod` entry point, DGR conflict guard, DevConsole commands, and embedded `0Harmony.dll` loader.
- `HarmonyBootstrap.cs` — Isolated Harmony 2 initialization.
- `FrameClock.cs` — Fixed 60 UPS clock, live UPS/FPS meters, `IsFixedTimeStep`/`VSync` management, and hybrid `timeBeginPeriod(1)` + Sleep/SpinWait frame pacer.
- `LoopPatches.cs` — Harmony patches for `MonoMain`, `Level`, and `Resolution`.
- `InterpolationManager.cs` — State snapshot, teleport-guarded interpolation, and exact state restoration.
- `DrawSideEffectPatches.cs` — State guards for `Draw()`/`PostDrawLayer()` side effects on interpolated sub-frames.
- `FPSMenuUI.cs` — Native interactive `F3` menu overlay (mouse + keyboard).
- `FPSConfig.cs` — Persistent `Options/unlockfps.ini` storage.
- `content/preview.png` & `content/screenshot.png` — Mod Manager icon & Steam Workshop preview artwork.
- `mod.conf` — Duck Game mod manifest (`MajorSupportedRevision = 1`, `NoCompilation = true`).
