# DuckGame UnlockFPS (`ClientMod`)

Mod de cliente (`ClientMod`) con **Harmony 2** para **Duck Game** (`v1.1 / DG 2020+`) que desbloquea los FPS por encima del límite original de 60 FPS manteniendo la simulación física y de red fija a **60 UPS exactos**, con **interpolación visual suave** y un **menú interactivo integrado con `F3`**.

## Características

- **60 UPS fijos + FPS desbloqueados:** desacopla `MonoMain.Update` (acumulador de alta precisión a 60 Hz) de `MonoMain.Draw`, permitiendo jugar a **120 / 144 / 165 / 240 / 360 FPS o ilimitados** (o sincronizado con `VSync` a los Hz reales de tu monitor).
- **Interpolación visual + suavizado sub-píxel:** interpola suavemente entidades dinámicas (`Thing`), patos, armas, proyectiles (`Bullet`), cámaras (`Camera`/`FollowCam`) y zonas de `ParallaxBackground` con protección anti-teletransporte (portales, Warpgun, spawns y pools de red) y ajuste de `Graphics.snap`.
- **Menú interactivo en tiempo real (`F3`):** funciona en cualquier pantalla (título, lobby, partida, pausa, arcade o editor), navegable con **mouse o teclado** (`↑`/`↓`, `←`/`→`, `Enter`, `F3`/`ESC`), mostrando medidores en vivo de `UPS` / `FPS` y el estado de `ModHash`.
- **Compatible con multijugador online vanilla:** hereda de `ClientMod` (`DisabledMod`), manteniendo `ModLoader.modHash == "nomods"` y sin pausar la sesión de red al abrir el menú.
- **Corrección de efectos acoplados a `Draw()`:**
  - Mantiene todas las animaciones `SpriteMap` a 60 Hz reales (`Graphics.frameFlipFlop`).
  - Evita que los Highlights / Replays (`Recorder.currentRecording.NextFrame()`) se aceleren o saturen.
  - Aísla el RNG global (`Rando.generator`) en sub-frames interpolados.
  - Protege mutaciones de estado en `Layer.Begin`, `ParallaxZone.RenderSprites`, `ContextBackgroundTile`, `ExplosionPart`, `HotnessAnimation`, `GameLevel`, `GameMode`, `Duck`, `Holster`, `ItemSpawner`, `TeamHat`, `TeamSelect2`, `PipeTileset`, `PineTree`, `ChaingunBullet`, `RockIntro`, `ConnectingScreen`, `JoinServer` y `DisconnectFromGame`.

## Controles y Comandos

| Atajo / Comando | Acción |
| :--- | :--- |
| **`F3`** | Abre o cierra el menú interactivo de **UnlockFPS** |
| **`ESC`** | Cierra el menú si está abierto |
| `fpsmenu` | Abre o cierra el menú desde la consola del juego |
| `fpscap <0\|60..1000>` | Cambia el límite de FPS (`0` = ilimitado, ej. `fpscap 165`, `fpscap 240`, `fpscap 0`) |
| `fpsvsync` | Alterna `VSync` (sincroniza con los Hz del monitor) |
| `fpsinterp` | Alterna la interpolación visual |
| `fpssnap` | Alterna el suavizado sub-píxel (`Graphics.snap`) |
| `fpsunlock` | Activa o desactiva el mod en caliente (vuelve a 60 FPS vanilla) |
| `fpsstatus` | Muestra la configuración actual y el `ModHash` |

Todos los cambios se guardan automáticamente en `fps_config.ini` dentro de la carpeta del mod.

## Compilación e Instalación

### Requisitos
- **Duck Game** (Steam, v1.1 / 2020+) con XNA Framework 4.0 instalado en Windows.
- **`0Harmony.dll` (v2.x)** en el directorio de Duck Game (o junto a este repositorio).
- **.NET SDK** (para Roslyn `csc.dll`) + .NET Framework 4.x en Windows.

### Compilar e instalar automáticamente
```powershell
.\build.ps1
```
El script detecta automáticamente tu instalación de Duck Game y tu carpeta de `Mods\<SteamID>\Mods\UnlockFPS` (también puedes pasar `-DuckGameDir`, `-InstallDir` o `-SkipInstall`).

## Estructura del Proyecto

- `UnlockFPSMod.cs` — Punto de entrada (`ClientMod`), registro de comandos y fallback de resolución para `0Harmony.dll`.
- `HarmonyBootstrap.cs` — Inicialización aislada de Harmony 2 y subsistemas.
- `FrameClock.cs` — Reloj de paso fijo a 60 UPS, medidores en vivo, control de `IsFixedTimeStep`/`VSync` y limitador híbrido (`timeBeginPeriod(1)` + Sleep/SpinWait).
- `LoopPatches.cs` — Parches Harmony sobre `MonoMain`, `Level` y `Resolution`.
- `InterpolationManager.cs` — Captura, interpolación con guardia anti-teletransporte y restauración exacta de estado.
- `DrawSideEffectPatches.cs` — Parches para evitar mutaciones de estado en métodos `Draw()`/`PostDrawLayer()` durante sub-frames.
- `FPSMenuUI.cs` — Menú interactivo nativo activado con `F3` (mouse + teclado).
- `FPSConfig.cs` — Persistencia en `fps_config.ini`.
- `mod.conf` — Configuración del mod (`MajorSupportedRevision = 1`, `NoCompilation = true`).
