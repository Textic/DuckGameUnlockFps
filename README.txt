# UnlockFPS — ClientMod para Duck Game (v1.1 / DG 2020+)

Desbloquea los FPS por encima de 60 FPS manteniendo la simulacion fisica y de red fija a 60 UPS exactos, con interpolacion visual suave y menu interactivo integrado con la tecla F3.

## Caracteristicas
- **Menu interactivo con F3**: funciona en cualquier pantalla (titulo, lobby, partida, pausa, arcade o editor) con mouse o teclado (Flechas + Enter, F3/ESC para cerrar).
- **Compatible con multijugador online vanilla**: hereda de `ClientMod`, mantiene `ModHash=nomods` y no pausa la red al abrir el menu.
- **60 UPS fijos + FPS desbloqueados**: presets rapidos `60`, `120`, `144`, `165`, `240`, `360` y `MAX` (ilimitado) o `VSync`.
- **Interpolacion visual + suavizado sub-pixel**: movimiento fluido de patos, armas, balas, camara y fondos parallax.
- **Correccion de efectos acoplados a `Draw()`**: animaciones `SpriteMap` a 60 Hz reales, Highlights/Replays sin acelerarse y aislamiento de RNG en particulas.

## Controles y Comandos de Consola
- Tecla **`F3`**: abre o cierra el menu de UnlockFPS.
- `fpsmenu` — abre o cierra el menu desde la consola.
- `fpscap <valor>` — cambia el limite de FPS (`0` = ilimitado, ej. `fpscap 165`, `fpscap 240`, `fpscap 0`).
- `fpsvsync` — alterna VSync (sincroniza con los Hz de tu monitor).
- `fpsinterp` — alterna la interpolacion visual entre ticks de 60 UPS.
- `fpssnap` — alterna el suavizado sub-pixel (`Graphics.snap`).
- `fpsunlock` — activa o desactiva el mod en caliente (vuelve a 60 FPS vanilla).
- `fpsstatus` — muestra la configuracion actual y el `ModHash`.

## Archivo de configuracion
Todos los cambios se guardan automaticamente en `fps_config.ini` dentro de `Mods\UnlockFPS\`.
