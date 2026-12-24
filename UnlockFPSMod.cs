using System;
using System.IO;
using System.Reflection;
using DuckGame;

namespace UnlockFPS
{
    // Inherits ClientMod (: DisabledMod : Mod) so ModLoader.modHash remains "nomods"
    // and online multiplayer stays 100% compatible with vanilla players.
    public class UnlockFPSMod : ClientMod
    {
        private const string EmbeddedHarmonyResource = "UnlockFPS.Libs.0Harmony.dll";
        private static string _modDirectory;
        private static bool _resolverHooked;
        private static bool _disabledForDGR;
        private static Assembly _cachedHarmony;

        private static bool IsDuckGameRebuilt()
        {
            try
            {
                Assembly dgAsm = typeof(MonoMain).Assembly;
                if (dgAsm.GetType("DuckGame.DGRSettings", false) != null ||
                    dgAsm.GetType("DuckGame.DGRDevs", false) != null ||
                    dgAsm.GetType("DuckGame.DGRebuilt", false) != null)
                {
                    return true;
                }
            }
            catch
            {
            }
            return false;
        }

        protected override void OnPreInitialize()
        {
            base.OnPreInitialize();

            _modDirectory = (configuration != null) ? configuration.directory : null;

            if (IsDuckGameRebuilt())
            {
                _disabledForDGR = true;
                DevConsole.Log("|DGYELLOW|[UnlockFPS] Duck Game Rebuilt detected - disabling UnlockFPS automatically to prevent conflicts.");
                return;
            }

            FPSConfig.Load(_modDirectory);

            if (!_resolverHooked)
            {
                _resolverHooked = true;
                AppDomain.CurrentDomain.AssemblyResolve += ResolveHarmony;
            }

            try
            {
                HarmonyBootstrap.Install();
                DevConsole.Log("|DGGREEN|[UnlockFPS] Harmony patches installed successfully.");
            }
            catch (Exception ex)
            {
                DevConsole.Log("|DGRED|[UnlockFPS] Failed to initialize Harmony: " + ex);
            }
        }

        protected override void OnStart()
        {
            base.OnStart();

            if (_disabledForDGR)
                return;

            // Reload config once user/Steam Options directory is fully initialized
            FPSConfig.Load(_modDirectory);
            FrameClock.ApplyGraphicsSettings(true);
            DevConsole.showFPS = FPSConfig.ShowFPSCounter;
            RegisterConsoleCommands();

            DevConsole.Log("|DGGREEN|[UnlockFPS] Ready! " + FPSConfig.Summary() + " | Press F3 to open the menu.");
        }

        private static Assembly ResolveHarmony(object sender, ResolveEventArgs args)
        {
            if (args == null || string.IsNullOrEmpty(args.Name))
                return null;

            if (!args.Name.StartsWith("0Harmony,", StringComparison.OrdinalIgnoreCase) &&
                !string.Equals(args.Name, "0Harmony", StringComparison.OrdinalIgnoreCase))
            {
                return null;
            }

            if (_cachedHarmony != null)
                return _cachedHarmony;

            // 1. Reuse an already-loaded 0Harmony assembly if another mod loaded it first
            try
            {
                foreach (Assembly asm in AppDomain.CurrentDomain.GetAssemblies())
                {
                    if (string.Equals(asm.GetName().Name, "0Harmony", StringComparison.OrdinalIgnoreCase))
                    {
                        _cachedHarmony = asm;
                        return _cachedHarmony;
                    }
                }
            }
            catch
            {
            }

            // 2. Load embedded 0Harmony.dll directly from inside UnlockFPS.dll (works on clean vanilla Steam installs)
            try
            {
                Assembly self = typeof(UnlockFPSMod).Assembly;
                using (Stream stream = self.GetManifestResourceStream(EmbeddedHarmonyResource))
                {
                    if (stream != null)
                    {
                        byte[] bytes = new byte[stream.Length];
                        int offset = 0;
                        while (offset < bytes.Length)
                        {
                            int read = stream.Read(bytes, offset, bytes.Length - offset);
                            if (read <= 0) break;
                            offset += read;
                        }
                        _cachedHarmony = Assembly.Load(bytes);
                        return _cachedHarmony;
                    }
                }
            }
            catch
            {
            }

            // 3. Fallback to loose 0Harmony.dll on disk if present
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
                        _cachedHarmony = Assembly.LoadFrom(p);
                        return _cachedHarmony;
                    }
                    catch
                    {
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
                    DevConsole.Log("|DGBLUE|[UnlockFPS] " + FPSConfig.Summary() + " | Usage: fpscap <0|60..1000>");
                    return;
                }
                int val = cmd.Arg<int>("fps");
                FPSConfig.TargetFPS = (val <= 0) ? 0 : Math.Max(60, Math.Min(1000, val));
                FPSConfig.Enabled = true;
                FPSConfig.VSync = false;
                FPSConfig.Save();
                FrameClock.ApplyGraphicsSettings(true);
                DevConsole.Log("|DGGREEN|[UnlockFPS] FPS Limit -> " + (FPSConfig.TargetFPS == 0 ? "Uncapped" : FPSConfig.TargetFPS + " FPS") + " (VSync OFF)");
            })
            {
                description = "Sets the FPS cap (0 = uncapped, e.g. fpscap 165, fpscap 240, fpscap 0)."
            });

            DevConsole.AddCommand(new CMD("fpsvsync", (Action)(() =>
            {
                FPSConfig.VSync = !FPSConfig.VSync;
                FPSConfig.Save();
                FrameClock.ApplyGraphicsSettings(true);
                DevConsole.Log("|DGGREEN|[UnlockFPS] VSync -> " + (FPSConfig.VSync ? "ON (Monitor Hz)" : "OFF"));
            }))
            {
                description = "Toggles VSync to sync with your monitor refresh rate."
            });

            DevConsole.AddCommand(new CMD("fpsinterp", (Action)(() =>
            {
                FPSConfig.Interpolation = !FPSConfig.Interpolation;
                FPSConfig.Save();
                InterpolationManager.Clear();
                FrameClock.ApplySnapSetting();
                DevConsole.Log("|DGGREEN|[UnlockFPS] Visual Interpolation -> " + (FPSConfig.Interpolation ? "ON" : "OFF"));
            }))
            {
                description = "Toggles visual interpolation between 60 UPS ticks."
            });

            DevConsole.AddCommand(new CMD("fpssnap", (Action)(() =>
            {
                FPSConfig.SmoothSubpixel = !FPSConfig.SmoothSubpixel;
                FPSConfig.Save();
                FrameClock.ApplySnapSetting();
                DevConsole.Log("|DGGREEN|[UnlockFPS] Sub-pixel Smoothing -> " + (FPSConfig.SmoothSubpixel ? "ON" : "OFF"));
            }))
            {
                description = "Toggles sub-pixel smoothing (Graphics.snap)."
            });

            DevConsole.AddCommand(new CMD("fpsunlock", (Action)(() =>
            {
                FPSConfig.Enabled = !FPSConfig.Enabled;
                FPSConfig.Save();
                InterpolationManager.Clear();
                FrameClock.ApplyGraphicsSettings(true);
                DevConsole.Log("|DGGREEN|[UnlockFPS] FPS Unlock -> " + (FPSConfig.Enabled ? "ENABLED" : "DISABLED (Vanilla 60 FPS)"));
            }))
            {
                description = "Toggles the UnlockFPS mod on or off live."
            });

            DevConsole.AddCommand(new CMD("fpsmenu", (Action)(() =>
            {
                FPSMenuUI.IsOpen = !FPSMenuUI.IsOpen;
            }))
            {
                description = "Opens or closes the interactive UnlockFPS menu (also bound to F3)."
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
                DevConsole.Log("|DGBLUE|[UnlockFPS] " + FPSConfig.Summary() + " | ModHash=" + hash + " | Config=" + (FPSConfig.ConfigPath ?? "none"));
            }))
            {
                description = "Shows the current UnlockFPS configuration, ModHash, and config path."
            });
        }
    }
}
