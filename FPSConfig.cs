using System;
using System.Globalization;
using System.IO;
using System.Text;

namespace UnlockFPS
{
    public static class FPSConfig
    {
        public static bool Enabled = true;
        // 0 = ilimitado, >0 = limite de FPS exacto (ej. 120, 144, 165, 240, 360)
        public static int TargetFPS = 240;
        public static bool VSync = false;
        public static bool Interpolation = true;
        public static bool SmoothSubpixel = true;
        public static bool ShowFPSCounter = false;
        public static bool MenuHotkey = true;
        public static int MaxLogicStepsPerFrame = 4;

        private static string _configPath;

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

        public static void Load(string modDirectory)
        {
            if (string.IsNullOrEmpty(modDirectory))
                return;

            _configPath = Path.Combine(modDirectory, "fps_config.ini");
            if (!File.Exists(_configPath))
            {
                Save();
                return;
            }

            try
            {
                string[] lines = File.ReadAllLines(_configPath);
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
                var sb = new StringBuilder();
                sb.AppendLine("# Configuracion de UnlockFPS para Duck Game (ClientMod)");
                sb.AppendLine("# Pulsa F3 dentro del juego para abrir el menu interactivo.");
                sb.AppendLine();
                sb.AppendLine("# Activa o desactiva el desbloqueo de FPS (true / false)");
                sb.AppendLine("Enabled=" + (Enabled ? "true" : "false"));
                sb.AppendLine();
                sb.AppendLine("# Limite de FPS cuando VSync=false (0 = ilimitado, recomendado 165 o 240)");
                sb.AppendLine("TargetFPS=" + TargetFPS.ToString(CultureInfo.InvariantCulture));
                sb.AppendLine();
                sb.AppendLine("# Sincronizacion vertical a los Hz de tu monitor (true / false)");
                sb.AppendLine("VSync=" + (VSync ? "true" : "false"));
                sb.AppendLine();
                sb.AppendLine("# Interpolacion visual entre ticks de 60 UPS para movimiento fluido (true / false)");
                sb.AppendLine("Interpolation=" + (Interpolation ? "true" : "false"));
                sb.AppendLine();
                sb.AppendLine("# Suavizado sub-pixel (evita saltos de 1/4 de pixel al interpolar) (true / false)");
                sb.AppendLine("SmoothSubpixel=" + (SmoothSubpixel ? "true" : "false"));
                sb.AppendLine();
                sb.AppendLine("# Mostrar contador nativo de UPS / FPS en la esquina superior izquierda (true / false)");
                sb.AppendLine("ShowFPSCounter=" + (ShowFPSCounter ? "true" : "false"));
                sb.AppendLine();
                sb.AppendLine("# Permitir tecla F3 para abrir/cerrar el menu de UnlockFPS (true / false)");
                sb.AppendLine("MenuHotkey=" + (MenuHotkey ? "true" : "false"));
                sb.AppendLine();
                sb.AppendLine("# Maximo de ticks logicos de 60 Hz a recuperar tras un tiron (por defecto 4)");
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
            string cap = VSync ? "VSync (Hz monitor)" : (TargetFPS <= 0 ? "Ilimitado" : TargetFPS + " FPS");
            return string.Format(
                "Enabled={0}, Cap={1}, Interp={2}, Subpixel={3}",
                Enabled, cap, Interpolation, SmoothSubpixel);
        }
    }
}
