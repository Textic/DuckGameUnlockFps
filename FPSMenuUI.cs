using System;
using System.Reflection;
using DuckGame;
using Microsoft.Xna.Framework.Graphics;
using XnaInput = Microsoft.Xna.Framework.Input;

namespace UnlockFPS
{
    internal static class FPSMenuUI
    {
        public static bool IsOpen;
        public static bool SuppressInputThisTick;

        private const float CanvasW = 640f;
        private const float CanvasH = 360f;
        private const float PanelW = 412f;
        private const float PanelH = 264f;
        private const float PanelX = (CanvasW - PanelW) * 0.5f;
        private const float PanelY = (CanvasH - PanelH) * 0.5f;

        private const int RowCount = 8;
        private static readonly int[] FpsPresets = new[] { 60, 120, 144, 165, 240, 360, 0 };

        private static int _selectedRow;
        private static int _hoveredPreset = -1;
        private static BitmapFont _font;
        private static Camera _camera;
        private static PropertyInfo _modHashProp;

        private static XnaInput.KeyboardState _prevKeys;
        private static XnaInput.MouseState _prevMouse;
        private static bool _inputInitialized;
        private static Vec2 _mouseCanvasPos;

        // Colores estilo Duck Game (limpio, oscuro y de alto contraste)
        private static readonly Color ColBackdrop = new Color(0, 0, 0, 150);
        private static readonly Color ColPanelBg = new Color(16, 20, 28, 242);
        private static readonly Color ColHeaderBg = new Color(26, 34, 48, 255);
        private static readonly Color ColBorder = new Color(92, 184, 255, 255);
        private static readonly Color ColBorderInner = new Color(42, 54, 74, 255);
        private static readonly Color ColRowHover = new Color(38, 54, 78, 235);
        private static readonly Color ColRowAlt = new Color(22, 27, 37, 210);
        private static readonly Color ColText = new Color(235, 240, 248, 255);
        private static readonly Color ColMuted = new Color(145, 160, 180, 255);
        private static readonly Color ColAccent = new Color(110, 205, 255, 255);
        private static readonly Color ColOn = new Color(95, 230, 125, 255);
        private static readonly Color ColOff = new Color(240, 100, 100, 255);
        private static readonly Color ColWarn = new Color(255, 205, 85, 255);
        private static readonly Color ColPillBg = new Color(32, 42, 58, 255);
        private static readonly Color ColPillActive = new Color(60, 145, 225, 255);
        private static readonly Color ColPillHover = new Color(55, 76, 108, 255);

        public static void Initialize()
        {
            _modHashProp = typeof(ModLoader).GetProperty("modHash", BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
        }

        private static void EnsureVisuals()
        {
            if (_camera == null)
            {
                _camera = new Camera(0f, 0f, CanvasW, CanvasH);
            }
            if (_font == null)
            {
                _font = new BitmapFont("biosFont", 8, -1);
            }
        }

        private static bool KeyJustPressed(XnaInput.KeyboardState cur, XnaInput.Keys key)
        {
            return cur.IsKeyDown(key) && !_prevKeys.IsKeyDown(key);
        }

        private static void PlayClick(bool soft = false)
        {
            try
            {
                SFX.Play(soft ? "textLetter" : "click", soft ? 0.45f : 0.65f, 0f, 0f, false);
            }
            catch
            {
            }
        }

        private static Vec2 GetMouseOnCanvas(XnaInput.MouseState ms)
        {
            float w = 0f;
            float h = 0f;
            try
            {
                if (MonoMain.instance != null && MonoMain.instance.Window != null)
                {
                    var bounds = MonoMain.instance.Window.ClientBounds;
                    w = bounds.Width;
                    h = bounds.Height;
                }
            }
            catch
            {
            }

            if (w <= 1f || h <= 1f)
            {
                w = Resolution.size.x;
                h = Resolution.size.y;
            }
            if (w <= 1f) w = 1280f;
            if (h <= 1f) h = 720f;

            return new Vec2((ms.X / w) * CanvasW, (ms.Y / h) * CanvasH);
        }

        // Llamado en cada ciclo de MonoMain.Update (incluso cuando esta pausado o con FPS desactivado)
        public static void UpdateInput()
        {
            SuppressInputThisTick = false;

            if (!MonoMain.started || NetworkDebugger.enabled)
                return;

            // Solo procesar input si la ventana tiene foco
            if (MonoMain.instance == null || !MonoMain.instance.IsActive)
            {
                _inputInitialized = false;
                return;
            }

            XnaInput.KeyboardState keys = XnaInput.Keyboard.GetState();
            XnaInput.MouseState mouse = XnaInput.Mouse.GetState();

            if (!_inputInitialized)
            {
                _prevKeys = keys;
                _prevMouse = mouse;
                _inputInitialized = true;
                return;
            }

            bool typingText = DevConsole.open || DuckNetwork.core.enteringText || Editor.enteringText;

            // Abrir / cerrar con F3
            if (FPSConfig.MenuHotkey && !typingText && KeyJustPressed(keys, XnaInput.Keys.F3))
            {
                IsOpen = !IsOpen;
                SuppressInputThisTick = true;
                PlayClick(false);
                if (IsOpen)
                {
                    Graphics.mouseVisible = true;
                }
                _prevKeys = keys;
                _prevMouse = mouse;
                return;
            }

            if (!IsOpen)
            {
                _prevKeys = keys;
                _prevMouse = mouse;
                return;
            }

            // Menu abierto: mantener cursor visible y bloquear input al juego
            SuppressInputThisTick = true;
            Graphics.mouseVisible = true;

            // Cerrar con ESC
            if (KeyJustPressed(keys, XnaInput.Keys.Escape))
            {
                IsOpen = false;
                PlayClick(false);
                _prevKeys = keys;
                _prevMouse = mouse;
                return;
            }

            // Navegacion por teclado
            if (KeyJustPressed(keys, XnaInput.Keys.Up) || KeyJustPressed(keys, XnaInput.Keys.W))
            {
                _selectedRow = (_selectedRow + RowCount - 1) % RowCount;
                PlayClick(true);
            }
            else if (KeyJustPressed(keys, XnaInput.Keys.Down) || KeyJustPressed(keys, XnaInput.Keys.S))
            {
                _selectedRow = (_selectedRow + 1) % RowCount;
                PlayClick(true);
            }
            else if (KeyJustPressed(keys, XnaInput.Keys.Left) || KeyJustPressed(keys, XnaInput.Keys.A))
            {
                ActivateRow(_selectedRow, -1);
            }
            else if (KeyJustPressed(keys, XnaInput.Keys.Right) || KeyJustPressed(keys, XnaInput.Keys.D))
            {
                ActivateRow(_selectedRow, 1);
            }
            else if (KeyJustPressed(keys, XnaInput.Keys.Enter) || KeyJustPressed(keys, XnaInput.Keys.Space))
            {
                ActivateRow(_selectedRow, 1);
            }

            // Interaccion con mouse
            _mouseCanvasPos = GetMouseOnCanvas(mouse);
            bool mouseMoved = mouse.X != _prevMouse.X || mouse.Y != _prevMouse.Y;
            bool leftClicked = mouse.LeftButton == XnaInput.ButtonState.Pressed &&
                               _prevMouse.LeftButton == XnaInput.ButtonState.Released;

            float mx = _mouseCanvasPos.x;
            float my = _mouseCanvasPos.y;

            _hoveredPreset = -1;
            float rowsStartY = PanelY + 52f;
            float rowH = 22f;

            for (int r = 0; r < RowCount; r++)
            {
                float ry = rowsStartY + r * rowH;
                if (mx >= PanelX + 10f && mx <= PanelX + PanelW - 10f && my >= ry && my < ry + rowH - 2f)
                {
                    if (mouseMoved || leftClicked)
                    {
                        _selectedRow = r;
                    }

                    // Fila 1 = presets de FPS clicables directamente
                    if (r == 1)
                    {
                        float pillsX = PanelX + 156f;
                        float pillW = 32f;
                        float pillGap = 2f;
                        for (int p = 0; p < FpsPresets.Length; p++)
                        {
                            float px = pillsX + p * (pillW + pillGap);
                            if (mx >= px && mx <= px + pillW && my >= ry + 2f && my <= ry + rowH - 4f)
                            {
                                _hoveredPreset = p;
                                if (leftClicked)
                                {
                                    ApplyFpsPreset(FpsPresets[p]);
                                    leftClicked = false;
                                }
                                break;
                            }
                        }
                    }

                    if (leftClicked)
                    {
                        ActivateRow(r, 1);
                        leftClicked = false;
                    }
                    break;
                }
            }

            // Clic fuera del panel cierra el menu
            if (leftClicked)
            {
                if (mx < PanelX || mx > PanelX + PanelW || my < PanelY || my > PanelY + PanelH)
                {
                    IsOpen = false;
                    PlayClick(false);
                }
            }

            _prevKeys = keys;
            _prevMouse = mouse;
        }

        private static void ApplyFpsPreset(int fps)
        {
            FPSConfig.TargetFPS = fps;
            FPSConfig.Enabled = true;
            FPSConfig.VSync = false;
            FPSConfig.Save();
            FrameClock.ApplyGraphicsSettings(true);
            PlayClick(false);
        }

        private static void StepFpsPreset(int dir)
        {
            int idx = -1;
            for (int i = 0; i < FpsPresets.Length; i++)
            {
                if (FpsPresets[i] == FPSConfig.TargetFPS)
                {
                    idx = i;
                    break;
                }
            }
            if (idx < 0)
            {
                idx = (dir > 0) ? 0 : FpsPresets.Length - 1;
            }
            else
            {
                idx = (idx + dir + FpsPresets.Length) % FpsPresets.Length;
            }
            ApplyFpsPreset(FpsPresets[idx]);
        }

        private static void ActivateRow(int row, int dir)
        {
            switch (row)
            {
                case 0: // Desbloquear FPS
                    FPSConfig.Enabled = !FPSConfig.Enabled;
                    FPSConfig.Save();
                    InterpolationManager.Clear();
                    FrameClock.ApplyGraphicsSettings(true);
                    PlayClick(false);
                    break;

                case 1: // Limite de FPS
                    StepFpsPreset(dir);
                    break;

                case 2: // VSync
                    FPSConfig.VSync = !FPSConfig.VSync;
                    if (FPSConfig.VSync) FPSConfig.Enabled = true;
                    FPSConfig.Save();
                    FrameClock.ApplyGraphicsSettings(true);
                    PlayClick(false);
                    break;

                case 3: // Interpolacion Visual
                    FPSConfig.Interpolation = !FPSConfig.Interpolation;
                    FPSConfig.Save();
                    InterpolationManager.Clear();
                    FrameClock.ApplySnapSetting();
                    PlayClick(false);
                    break;

                case 4: // Suavizado Sub-pixel
                    FPSConfig.SmoothSubpixel = !FPSConfig.SmoothSubpixel;
                    FPSConfig.Save();
                    FrameClock.ApplySnapSetting();
                    PlayClick(false);
                    break;

                case 5: // Contador UPS / FPS
                    FPSConfig.ShowFPSCounter = !FPSConfig.ShowFPSCounter;
                    DevConsole.showFPS = FPSConfig.ShowFPSCounter;
                    FPSConfig.Save();
                    PlayClick(false);
                    break;

                case 6: // Restaurar valores
                    FPSConfig.ResetDefaults();
                    DevConsole.showFPS = FPSConfig.ShowFPSCounter;
                    InterpolationManager.Clear();
                    FrameClock.ApplyGraphicsSettings(true);
                    PlayClick(false);
                    break;

                case 7: // Cerrar menu
                    IsOpen = false;
                    PlayClick(false);
                    break;
            }
        }

        private static string GetModHashSafe()
        {
            try
            {
                if (_modHashProp != null)
                {
                    string h = _modHashProp.GetValue(null, null) as string;
                    if (!string.IsNullOrEmpty(h)) return h;
                }
            }
            catch
            {
            }
            return "nomods";
        }

        public static void Draw()
        {
            if (!IsOpen || !MonoMain.started || NetworkDebugger.enabled)
                return;
            if (Graphics.screenCapture != null || Graphics.screenTarget != null)
                return;

            EnsureVisuals();

            bool prevSnap = Graphics.doSnap;
            Recording savedRec = Recorder.currentRecording;
            Recorder.currentRecording = null;
            Graphics.doSnap = false;

            try
            {
                Graphics.screen.Begin(
                    SpriteSortMode.FrontToBack,
                    BlendState.AlphaBlend,
                    SamplerState.PointClamp,
                    DepthStencilState.None,
                    RasterizerState.CullNone,
                    null,
                    _camera.getMatrix());

                // Fondo atenuado
                Graphics.DrawRect(new Vec2(0f, 0f), new Vec2(CanvasW, CanvasH), ColBackdrop, 0.80f, true, 1f);

                // Caja principal + borde doble
                Graphics.DrawRect(new Vec2(PanelX - 2f, PanelY - 2f), new Vec2(PanelX + PanelW + 2f, PanelY + PanelH + 2f), ColBorder, 0.81f, true, 1f);
                Graphics.DrawRect(new Vec2(PanelX, PanelY), new Vec2(PanelX + PanelW, PanelY + PanelH), ColPanelBg, 0.82f, true, 1f);

                // Cabecera
                Graphics.DrawRect(new Vec2(PanelX, PanelY), new Vec2(PanelX + PanelW, PanelY + 42f), ColHeaderBg, 0.83f, true, 1f);
                Graphics.DrawRect(new Vec2(PanelX, PanelY + 42f), new Vec2(PanelX + PanelW, PanelY + 43f), ColBorderInner, 0.84f, true, 1f);

                // Titulo
                _font.scale = new Vec2(1.5f, 1.5f);
                _font.Draw("UNLOCK FPS", PanelX + 12f, PanelY + 9f, ColAccent, 0.86f, null, false);

                // Medidores en vivo UPS / FPS
                _font.scale = new Vec2(1f, 1f);
                string liveStats = string.Format("{0} UPS  |  {1} FPS", FrameClock.CurrentUPS, FrameClock.CurrentFPS);
                float statsW = _font.GetWidth(liveStats, false, null);
                Color statsCol = (FrameClock.CurrentFPS > 65) ? ColOn : ColWarn;
                _font.Draw(liveStats, PanelX + PanelW - statsW - 12f, PanelY + 10f, statsCol, 0.86f, null, false);

                // Subtitulo estado online
                bool vanillaOnline = (GetModHashSafe() == "nomods");
                string sub = vanillaOnline ? "CLIENTMOD  -  ONLINE VANILLA OK" : "CLIENTMOD  -  MODS ACTIVOS";
                _font.Draw(sub, PanelX + 12f, PanelY + 28f, vanillaOnline ? ColOn : ColMuted, 0.86f, null, false);

                // Filas de opciones
                float rowsStartY = PanelY + 52f;
                float rowH = 22f;

                DrawToggleRow(0, rowsStartY, rowH, "Desbloquear FPS", FPSConfig.Enabled, "ON", "OFF (60)");
                DrawPresetRow(1, rowsStartY + rowH * 1f, rowH);
                DrawToggleRow(2, rowsStartY + rowH * 2f, rowH, "VSync (Hz monitor)", FPSConfig.VSync, "ON", "OFF");
                DrawToggleRow(3, rowsStartY + rowH * 3f, rowH, "Interpolacion Visual", FPSConfig.Interpolation, "ON (SUAVE)", "OFF");
                DrawToggleRow(4, rowsStartY + rowH * 4f, rowH, "Suavizado Sub-pixel", FPSConfig.SmoothSubpixel, "ON", "OFF");
                DrawToggleRow(5, rowsStartY + rowH * 5f, rowH, "Contador UPS / FPS", DevConsole.showFPS, "VISIBLE", "OCULTO");
                DrawActionRow(6, rowsStartY + rowH * 6f, rowH, "Restaurar Valores", "[ RESET ]", ColWarn);
                DrawActionRow(7, rowsStartY + rowH * 7f, rowH, "Cerrar Menu", "[ F3 / ESC ]", ColAccent);

                // Pie de pagina con ayuda
                float footerY = PanelY + PanelH - 32f;
                Graphics.DrawRect(new Vec2(PanelX, footerY), new Vec2(PanelX + PanelW, footerY + 1f), ColBorderInner, 0.84f, true, 1f);
                _font.scale = new Vec2(0.85f, 0.85f);
                _font.Draw("Mouse o Flechas + Enter   |   F3 / ESC: Cerrar", PanelX + 12f, footerY + 7f, ColMuted, 0.86f, null, false);
                _font.Draw("Cambios aplicados al instante y guardados en fps_config.ini", PanelX + 12f, footerY + 18f, new Color(105, 120, 142, 255), 0.86f, null, false);

                // Pequeño cursor visual dentro del canvas para feedback exacto
                float cx = _mouseCanvasPos.x;
                float cy = _mouseCanvasPos.y;
                if (cx >= PanelX && cx <= PanelX + PanelW && cy >= PanelY && cy <= PanelY + PanelH)
                {
                    Graphics.DrawRect(new Vec2(cx - 2f, cy - 2f), new Vec2(cx + 2f, cy + 2f), ColAccent, 0.95f, true, 1f);
                }

                Graphics.screen.End();
            }
            catch
            {
                try { Graphics.screen.End(); } catch { }
            }
            finally
            {
                Graphics.doSnap = prevSnap;
                Recorder.currentRecording = savedRec;
            }
        }

        private static void DrawRowBackground(int row, float y, float rowH)
        {
            bool sel = (row == _selectedRow);
            Color bg = sel ? ColRowHover : ((row % 2 == 1) ? ColRowAlt : new Color(0, 0, 0, 0));
            if (bg.a > 0)
            {
                Graphics.DrawRect(new Vec2(PanelX + 10f, y), new Vec2(PanelX + PanelW - 10f, y + rowH - 2f), bg, 0.83f, true, 1f);
            }
            if (sel)
            {
                Graphics.DrawRect(new Vec2(PanelX + 10f, y), new Vec2(PanelX + 13f, y + rowH - 2f), ColAccent, 0.85f, true, 1f);
            }
        }

        private static void DrawToggleRow(int row, float y, float rowH, string label, bool value, string onText, string offText)
        {
            DrawRowBackground(row, y, rowH);
            _font.scale = new Vec2(1f, 1f);
            bool sel = (row == _selectedRow);
            string prefix = sel ? "> " : "  ";
            _font.Draw(prefix + label, PanelX + 16f, y + 6f, sel ? Color.White : ColText, 0.86f, null, false);

            string badge = value ? ("[ " + onText + " ]") : ("[ " + offText + " ]");
            float bw = _font.GetWidth(badge, false, null);
            _font.Draw(badge, PanelX + PanelW - bw - 18f, y + 6f, value ? ColOn : ColOff, 0.86f, null, false);
        }

        private static void DrawActionRow(int row, float y, float rowH, string label, string actionText, Color actionColor)
        {
            DrawRowBackground(row, y, rowH);
            _font.scale = new Vec2(1f, 1f);
            bool sel = (row == _selectedRow);
            string prefix = sel ? "> " : "  ";
            _font.Draw(prefix + label, PanelX + 16f, y + 6f, sel ? Color.White : ColText, 0.86f, null, false);

            float bw = _font.GetWidth(actionText, false, null);
            _font.Draw(actionText, PanelX + PanelW - bw - 18f, y + 6f, actionColor, 0.86f, null, false);
        }

        private static void DrawPresetRow(int row, float y, float rowH)
        {
            DrawRowBackground(row, y, rowH);
            _font.scale = new Vec2(1f, 1f);
            bool sel = (row == _selectedRow);
            string prefix = sel ? "> " : "  ";
            _font.Draw(prefix + "Limite FPS", PanelX + 16f, y + 6f, sel ? Color.White : ColText, 0.86f, null, false);

            float pillsX = PanelX + 156f;
            float pillW = 32f;
            float pillGap = 2f;

            _font.scale = new Vec2(0.85f, 0.85f);
            for (int i = 0; i < FpsPresets.Length; i++)
            {
                int val = FpsPresets[i];
                float px = pillsX + i * (pillW + pillGap);
                bool active = FPSConfig.Enabled && !FPSConfig.VSync && FPSConfig.TargetFPS == val;
                bool hovered = (_hoveredPreset == i);

                Color pbg = active ? ColPillActive : (hovered ? ColPillHover : ColPillBg);
                Graphics.DrawRect(new Vec2(px, y + 2f), new Vec2(px + pillW, y + rowH - 4f), pbg, 0.85f, true, 1f);

                string txt = (val == 0) ? "MAX" : val.ToString();
                float tw = _font.GetWidth(txt, false, null);
                Color tcol = active ? Color.White : (FPSConfig.VSync ? ColMuted : ColText);
                _font.Draw(txt, px + (pillW - tw) * 0.5f, y + 6f, tcol, 0.87f, null, false);
            }
            _font.scale = new Vec2(1f, 1f);
        }
    }
}
