# UnlockFPS — ClientMod for Duck Game (v1.1 / DG 2020+)

Self-contained ClientMod that unlocks FPS above 60 FPS while keeping physics and networking locked at 60 UPS, with smooth visual interpolation and an interactive F3 menu.

## Features
- Self-contained: 0Harmony.dll is embedded inside UnlockFPS.dll (no extra setup required).
- Interactive F3 menu: works on any screen (title, lobby, match, pause, arcade, editor) with mouse or keyboard (Arrows + Enter, F3/ESC to close).
- Vanilla online multiplayer compatible: inherits ClientMod (ModHash=nomods) and does not pause networking when open.
- Fixed 60 UPS + Unlocked FPS: quick presets for 60, 120, 144, 165, 240, 360, MAX (uncapped), or VSync.
- Visual interpolation + sub-pixel smoothing for ducks, weapons, bullets, camera, and parallax layers.
- Fixes Draw()-coupled side effects: true 60 Hz SpriteMap animations, normal-speed Highlights/Replays, and isolated sub-frame RNG.
- Automatically disables itself if Duck Game Rebuilt (DGR) is detected.

## Controls & Console Commands
- F3: open or close the UnlockFPS menu.
- fpsmenu: toggle the menu from DevConsole.
- fpscap <value>: set FPS limit (0 = uncapped, e.g. fpscap 165, fpscap 240, fpscap 0).
- fpsvsync: toggle VSync (sync to monitor refresh rate).
- fpsinterp: toggle visual interpolation between 60 UPS ticks.
- fpssnap: toggle sub-pixel smoothing (Graphics.snap).
- fpsunlock: toggle the mod on/off live (returns to vanilla 60 FPS).
- fpsstatus: show current settings, ModHash, and config path.

## Configuration
All changes are automatically saved to your Duck Game Options\unlockfps.ini directory so Steam Workshop updates never reset your settings.
