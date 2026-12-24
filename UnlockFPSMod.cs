using System;
using System.IO;
using System.Reflection;
using DuckGame;

namespace UnlockFPS
{
    // Hereda de ClientMod (: DisabledMod : Mod) para NO alterar ModLoader.modHash
    // y mantener 100% compatibilidad con lobbies multijugador online vanilla.
    public class UnlockFPSMod : ClientMod
    {
        private static string _modDirectory;
        private static bool _resolverHooked;

        protected override void OnPreInitialize()
        {
            base.OnPreInitialize();

            _modDirectory = (configuration != null) ? configuration.directory : null;
            FPSConfig.Load(_modDirectory);

            if (!_resolverHooked)
            {
                _resolverHooked = true;
                AppDomain.CurrentDomain.AssemblyResolve += ResolveHarmonyFallback;
            }

            try
            {
                HarmonyBootstrap.Install();
                DevConsole.Log("|DGGREEN|[UnlockFPS] Parches Harmony aplicados correctamente.");
            }
            catch (Exception ex)
            {
                DevConsole.Log("|DGRED|[UnlockFPS] Error al inicializar Harmony: " + ex);
            }
        }

        protected override void OnStart()
        {
            base.OnStart();

            FrameClock.ApplyGraphicsSettings(true);
            DevConsole.showFPS = FPSConfig.ShowFPSCounter;
            RegisterConsoleCommands();

            DevConsole.Log("|DGGREEN|[UnlockFPS] Listo! " + FPSConfig.Summary() + " | Pulsa F3 para abrir el menu.");
        }

        private static Assembly ResolveHarmonyFallback(object sender, ResolveEventArgs args)
        {
            if (args == null || string.IsNullOrEmpty(args.Name))
                return null;

            if (args.Name.StartsWith("0Harmony,", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(args.Name, "0Harmony", StringComparison.OrdinalIgnoreCase))
            {
                string[] searchPaths = new[]
                {
                    Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "0Harmony.dll"),
                    string.IsNullOrEmpty(_modDirectory) ? null : Path.Combine(_modDirectory, "0Harmony.dll")
                };

                foreach (string p in searchPaths)
                {
                    if (!string.IsNullOrEmpty(p) && File.Exists(p))
                    {
                        try
                        {
                            return Assembly.LoadFrom(p);
                        }
                        catch
                        {
                        }
                    }
                }
            }

            return null;
        }

        private static void RegisterConsoleCommands()
        {
            DevConsole.AddCommand(new CMD("fpscap", new CMD.Argument[] { new CMD.Integer("fps", true) }, delegate(CMD cmd)
            {
                if (!cmd.HasArg<int>("fps"))
                {
                    DevConsole.Log("|DGBLUE|[UnlockFPS] " + FPSConfig.Summary() + " | Uso: fpscap <0|60..1000>");
                    return;
                }
                int val = cmd.Arg<int>("fps");
                FPSConfig.TargetFPS = (val <= 0) ? 0 : Math.Max(60, Math.Min(1000, val));
                FPSConfig.Enabled = true;
                FPSConfig.VSync = false;
                FPSConfig.Save();
                FrameClock.ApplyGraphicsSettings(true);
                DevConsole.Log("|DGGREEN|[UnlockFPS] Limite de FPS -> " + (FPSConfig.TargetFPS == 0 ? "Ilimitado" : FPSConfig.TargetFPS + " FPS") + " (VSync OFF)");
            })
            {
                description = "Define el limite de FPS (0 = ilimitado, ej: fpscap 165, fpscap 240, fpscap 0)."
            });

            DevConsole.AddCommand(new CMD("fpsvsync", (Action)(() =>
            {
                FPSConfig.VSync = !FPSConfig.VSync;
                FPSConfig.Save();
                FrameClock.ApplyGraphicsSettings(true);
                DevConsole.Log("|DGGREEN|[UnlockFPS] VSync -> " + (FPSConfig.VSync ? "ON (Hz del monitor)" : "OFF"));
            }))
            {
                description = "Alterna VSync para sincronizar con los Hz de tu monitor."
            });

            DevConsole.AddCommand(new CMD("fpsinterp", (Action)(() =>
            {
                FPSConfig.Interpolation = !FPSConfig.Interpolation;
                FPSConfig.Save();
                InterpolationManager.Clear();
                FrameClock.ApplySnapSetting();
                DevConsole.Log("|DGGREEN|[UnlockFPS] Interpolacion visual -> " + (FPSConfig.Interpolation ? "ON" : "OFF"));
            }))
            {
                description = "Alterna la interpolacion visual entre ticks de 60 UPS."
            });

            DevConsole.AddCommand(new CMD("fpssnap", (Action)(() =>
            {
                FPSConfig.SmoothSubpixel = !FPSConfig.SmoothSubpixel;
                FPSConfig.Save();
                FrameClock.ApplySnapSetting();
                DevConsole.Log("|DGGREEN|[UnlockFPS] Suavizado sub-pixel -> " + (FPSConfig.SmoothSubpixel ? "ON" : "OFF"));
            }))
            {
                description = "Alterna el suavizado sub-pixel (Graphics.snap)."
            });

            DevConsole.AddCommand(new CMD("fpsunlock", (Action)(() =>
            {
                FPSConfig.Enabled = !FPSConfig.Enabled;
                FPSConfig.Save();
                InterpolationManager.Clear();
                FrameClock.ApplyGraphicsSettings(true);
                DevConsole.Log("|DGGREEN|[UnlockFPS] Desbloqueo de FPS -> " + (FPSConfig.Enabled ? "ACTIVADO" : "DESACTIVADO (60 FPS vanilla)"));
            }))
            {
                description = "Activa o desactiva por completo el mod UnlockFPS."
            });

            DevConsole.AddCommand(new CMD("fpsmenu", (Action)(() =>
            {
                FPSMenuUI.IsOpen = !FPSMenuUI.IsOpen;
            }))
            {
                description = "Abre o cierra el menu interactivo de UnlockFPS (tambien con F3)."
            });

            DevConsole.AddCommand(new CMD("fpsstatus", (Action)(() =>
            {
                string hash = "unknown";
                try
                {
                    PropertyInfo prop = typeof(ModLoader).GetProperty("modHash", BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
                    if (prop != null)
                        hash = (prop.GetValue(null, null) as string) ?? "null";
                }
                catch { }
                DevConsole.Log("|DGBLUE|[UnlockFPS] " + FPSConfig.Summary() + " | ModHash=" + hash);
            }))
            {
                description = "Muestra el estado actual de UnlockFPS y el modHash."
            });
        }
    }
}
