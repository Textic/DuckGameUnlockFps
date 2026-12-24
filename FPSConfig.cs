using System;
using System.Globalization;
using System.IO;
using System.Text;
using DuckGame;

namespace UnlockFPS
{
    public static class FPSConfig
    {
        public static bool Enabled = true;
        // 0 = uncapped, >0 = exact FPS limit (e.g. 120, 144, 165, 240, 360)
        public static int TargetFPS = 240;
        public static bool VSync = false;
        public static bool Interpolation = true;
        public static bool SmoothSubpixel = true;
        public static bool ShowFPSCounter = false;
        public static bool MenuHotkey = true;
        public static int MaxLogicStepsPerFrame = 4;

        private static string _configPath;

        public static string ConfigPath
        {
            get { return _configPath; }
        }

        public static void ResetDefaults()
        {
            Enabled = true;
            TargetFPS = 240;
            VSync = false;
            Interpolation = true;
            SmoothSubpixel = true;
            ShowFPSCounter = false;
            MenuHotkey = true;
            MaxLogicStepsPerFrame = 4;
            Save();
        }

        private static string ResolveConfigPath(string modDirectory)
        {
            // Store inside Duck Game's persistent user Options directory so Steam Workshop
            // updates never overwrite user settings and UPLOAD never packages personal configs.
            try
            {
                string optDir = DuckFile.optionsDirectory;
                if (!string.IsNullOrEmpty(optDir))
                {
                    if (!Directory.Exists(optDir))
                        Directory.CreateDirectory(optDir);
                    return Path.Combine(optDir, "unlockfps.ini");
                }
            }
            catch
            {
            }

            try
            {
                string saveDir = DuckFile.saveDirectory;
                if (!string.IsNullOrEmpty(saveDir))
                {
                    if (!Directory.Exists(saveDir))
                        Directory.CreateDirectory(saveDir);
                    return Path.Combine(saveDir, "unlockfps.ini");
                }
            }
            catch
            {
            }

            if (!string.IsNullOrEmpty(modDirectory))
                return Path.Combine(modDirectory, "unlockfps.ini");

            return null;
        }

        public static void Load(string modDirectory)
        {
            _configPath = ResolveConfigPath(modDirectory);
            if (string.IsNullOrEmpty(_configPath))
                return;

            // One-time migration from legacy in-mod-folder fps_config.ini
            string sourceToRead = _configPath;
            bool migrated = false;
            if (!File.Exists(_configPath) && !string.IsNullOrEmpty(modDirectory))
            {
                string legacyPath = Path.Combine(modDirectory, "fps_config.ini");
                if (File.Exists(legacyPath))
                {
                    sourceToRead = legacyPath;
                    migrated = true;
                }
            }

            if (!File.Exists(sourceToRead))
            {
                Save();
                return;
            }

            try
            {
                string[] lines = File.ReadAllLines(sourceToRead);
                foreach (string raw in lines)
                {
                    string line = raw.Trim();
                    if (line.Length == 0 || line.StartsWith("#") || line.StartsWith(";"))
                        continue;

                    int eq = line.IndexOf('=');
                    if (eq <= 0)
                        continue;

                    string key = line.Substring(0, eq).Trim().ToLowerInvariant();
                    string val = line.Substring(eq + 1).Trim();

                    switch (key)
                    {
                        case "enabled":
                            Enabled = ParseBool(val, Enabled);
                            break;
                        case "targetfps":
                            int fps;
                            if (int.TryParse(val, NumberStyles.Integer, CultureInfo.InvariantCulture, out fps))
                                TargetFPS = (fps <= 0) ? 0 : Math.Max(60, Math.Min(1000, fps));
                            break;
                        case "vsync":
                            VSync = ParseBool(val, VSync);
                            break;
                        case "interpolation":
                            Interpolation = ParseBool(val, Interpolation);
                            break;
                        case "smoothsubpixel":
                            SmoothSubpixel = ParseBool(val, SmoothSubpixel);
                            break;
                        case "showfpscounter":
                            ShowFPSCounter = ParseBool(val, ShowFPSCounter);
                            break;
                        case "menuhotkey":
                        case "showfpshotkey":
                            MenuHotkey = ParseBool(val, MenuHotkey);
                            break;
                        case "maxlogicsteps":
                            int steps;
                            if (int.TryParse(val, NumberStyles.Integer, CultureInfo.InvariantCulture, out steps))
                                MaxLogicStepsPerFrame = Math.Max(1, Math.Min(10, steps));
                            break;
                    }
                }

                if (migrated)
                {
                    Save();
                }
            }
            catch
            {
            }
        }

        public static void Save()
        {
            if (string.IsNullOrEmpty(_configPath))
                return;

            try
            {
                string dir = Path.GetDirectoryName(_configPath);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                    Directory.CreateDirectory(dir);

                var sb = new StringBuilder();
                sb.AppendLine("# UnlockFPS Configuration for Duck Game (ClientMod)");
                sb.AppendLine("# Press F3 in-game to open the interactive menu.");
                sb.AppendLine();
                sb.AppendLine("# Enable or disable FPS unlocking (true / false)");
                sb.AppendLine("Enabled=" + (Enabled ? "true" : "false"));
                sb.AppendLine();
                sb.AppendLine("# FPS cap when VSync=false (0 = uncapped, recommended 165 or 240)");
                sb.AppendLine("TargetFPS=" + TargetFPS.ToString(CultureInfo.InvariantCulture));
                sb.AppendLine();
                sb.AppendLine("# Vertical sync to your monitor refresh rate (true / false)");
                sb.AppendLine("VSync=" + (VSync ? "true" : "false"));
                sb.AppendLine();
                sb.AppendLine("# Visual interpolation between 60 UPS ticks for smooth motion (true / false)");
                sb.AppendLine("Interpolation=" + (Interpolation ? "true" : "false"));
                sb.AppendLine();
                sb.AppendLine("# Sub-pixel smoothing (avoids 1/4-pixel snapping while interpolating) (true / false)");
                sb.AppendLine("SmoothSubpixel=" + (SmoothSubpixel ? "true" : "false"));
                sb.AppendLine();
                sb.AppendLine("# Show native UPS / FPS counter in top-left corner (true / false)");
                sb.AppendLine("ShowFPSCounter=" + (ShowFPSCounter ? "true" : "false"));
                sb.AppendLine();
                sb.AppendLine("# Allow F3 key to toggle the UnlockFPS menu (true / false)");
                sb.AppendLine("MenuHotkey=" + (MenuHotkey ? "true" : "false"));
                sb.AppendLine();
                sb.AppendLine("# Maximum 60 Hz logic catch-up ticks per frame after a hitch (default 4)");
                sb.AppendLine("MaxLogicSteps=" + MaxLogicStepsPerFrame.ToString(CultureInfo.InvariantCulture));

                File.WriteAllText(_configPath, sb.ToString(), Encoding.UTF8);
            }
            catch
            {
            }
        }

        private static bool ParseBool(string val, bool fallback)
        {
            string v = val.ToLowerInvariant();
            if (v == "true" || v == "1" || v == "yes" || v == "on") return true;
            if (v == "false" || v == "0" || v == "no" || v == "off") return false;
            return fallback;
        }

        public static string Summary()
        {
            string cap = VSync ? "VSync (Monitor Hz)" : (TargetFPS <= 0 ? "Uncapped" : TargetFPS + " FPS");
            return string.Format(
                "Enabled={0}, Cap={1}, Interp={2}, Subpixel={3}",
                Enabled, cap, Interpolation, SmoothSubpixel);
        }
    }
}
