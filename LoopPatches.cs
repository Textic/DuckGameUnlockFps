using System;
using System.Diagnostics;
using System.Reflection;
using DuckGame;
using HarmonyLib;
using Microsoft.Xna.Framework;

namespace UnlockFPS
{
    internal static class LoopPatches
    {
        private static bool _inOriginalUpdate;
        private static Action<MonoMain, GameTime> _invokeMonoUpdate;
        private static FieldInfo _loopTimerField;
        private static FieldInfo _pauseMaterialField;

        public static void Apply(Harmony harmony)
        {
            MethodInfo updateMethod = AccessTools.Method(typeof(MonoMain), "Update", new[] { typeof(GameTime) });
            if (updateMethod != null)
            {
                _invokeMonoUpdate = (Action<MonoMain, GameTime>)Delegate.CreateDelegate(typeof(Action<MonoMain, GameTime>), updateMethod);
                harmony.Patch(
                    updateMethod,
                    prefix: new HarmonyMethod(typeof(LoopPatches), "MonoMain_Update_Prefix"));
            }

            _loopTimerField = AccessTools.Field(typeof(MonoMain), "_loopTimer");
            _pauseMaterialField = AccessTools.Field(typeof(MonoMain), "_pauseMaterial");

            MethodInfo runDrawMethod = AccessTools.Method(typeof(MonoMain), "RunDraw", new[] { typeof(GameTime) });
            if (runDrawMethod != null)
            {
                harmony.Patch(
                    runDrawMethod,
                    prefix: new HarmonyMethod(typeof(LoopPatches), "MonoMain_RunDraw_Prefix"),
                    postfix: new HarmonyMethod(typeof(LoopPatches), "MonoMain_RunDraw_Postfix"),
                    finalizer: new HarmonyMethod(typeof(LoopPatches), "MonoMain_RunDraw_Finalizer"));
            }

            MethodInfo drawMethod = AccessTools.Method(typeof(MonoMain), "Draw", new[] { typeof(GameTime) });
            if (drawMethod != null)
            {
                harmony.Patch(
                    drawMethod,
                    postfix: new HarmonyMethod(typeof(LoopPatches), "MonoMain_Draw_Postfix"));
            }

            MethodInfo updateLevelMethod = AccessTools.Method(typeof(Level), "UpdateCurrentLevel");
            if (updateLevelMethod != null)
            {
                harmony.Patch(
                    updateLevelMethod,
                    prefix: new HarmonyMethod(typeof(LoopPatches), "Level_UpdateCurrentLevel_Prefix"),
                    finalizer: new HarmonyMethod(typeof(LoopPatches), "Level_UpdateCurrentLevel_Finalizer"));
            }

            MethodInfo drawLevelMethod = AccessTools.Method(typeof(Level), "DrawCurrentLevel");
            if (drawLevelMethod != null)
            {
                harmony.Patch(
                    drawLevelMethod,
                    prefix: new HarmonyMethod(typeof(LoopPatches), "Level_DrawCurrentLevel_Prefix"),
                    finalizer: new HarmonyMethod(typeof(LoopPatches), "Level_DrawCurrentLevel_Finalizer"));
            }

            MethodInfo resApplyMethod = AccessTools.Method(typeof(Resolution), "Apply");
            if (resApplyMethod != null)
            {
                harmony.Patch(
                    resApplyMethod,
                    prefix: new HarmonyMethod(typeof(LoopPatches), "Resolution_Apply_Prefix"),
                    postfix: new HarmonyMethod(typeof(LoopPatches), "Resolution_Apply_Postfix"));
            }

            MethodInfo killMethod = AccessTools.Method(typeof(MonoMain), "KillEverything");
            if (killMethod != null)
            {
                harmony.Patch(
                    killMethod,
                    prefix: new HarmonyMethod(typeof(LoopPatches), "MonoMain_KillEverything_Prefix"));
            }
        }

        private static bool MonoMain_Update_Prefix(MonoMain __instance, GameTime gameTime)
        {
            if (_inOriginalUpdate)
                return true;

            // Actualizar input del menu F3 siempre (incluso si UnlockFPS esta en OFF o en pausa)
            FPSMenuUI.UpdateInput();

            if (!FPSConfig.Enabled || !MonoMain.started || NetworkDebugger.enabled)
            {
                FrameClock.ResetClocks();
                FrameClock.RecordLogicTick();
                if (FPSMenuUI.IsOpen)
                {
                    // Dejar correr el Update vanilla y luego asegurar cursor visible
                    _inOriginalUpdate = true;
                    try
                    {
                        _invokeMonoUpdate(__instance, gameTime);
                    }
                    finally
                    {
                        _inOriginalUpdate = false;
                    }
                    Graphics.mouseVisible = true;
                    return false;
                }
                return true;
            }

            if (__instance.IsFixedTimeStep)
            {
                __instance.IsFixedTimeStep = false;
            }

            double dt = FrameClock.SampleDeltaSeconds();
            FrameClock.Accumulator += dt;

            int steps = 0;
            int maxSteps = FPSConfig.MaxLogicStepsPerFrame;
            bool ranLogic = false;

            while (FrameClock.Accumulator >= FrameClock.FixedDt && steps < maxSteps)
            {
                InterpolationManager.CapturePreUpdateState();

                _inOriginalUpdate = true;
                try
                {
                    _invokeMonoUpdate(__instance, gameTime);
                }
                finally
                {
                    _inOriginalUpdate = false;
                }

                FrameClock.Accumulator -= FrameClock.FixedDt;
                FrameClock.LogicTickCounter++;
                FrameClock.LogicTickSeed = (FrameClock.LogicTickCounter * 1103515245 + 12345) & 0x7FFFFFFF;
                FrameClock.RecordLogicTick();
                steps++;
                ranLogic = true;
            }

            if (FPSMenuUI.IsOpen)
            {
                Graphics.mouseVisible = true;
            }

            if (FrameClock.Accumulator >= FrameClock.FixedDt)
            {
                FrameClock.Accumulator = FrameClock.FixedDt * 0.5;
            }

            if (!ranLogic && _loopTimerField != null)
            {
                var sw = _loopTimerField.GetValue(null) as Stopwatch;
                if (sw != null && sw.IsRunning)
                {
                    sw.Restart();
                }
            }

            FrameClock.IsLogicDrawFrame = ranLogic;
            FrameClock.Alpha = (float)(FrameClock.Accumulator / FrameClock.FixedDt);
            if (FrameClock.Alpha < 0f) FrameClock.Alpha = 0f;
            if (FrameClock.Alpha > 1f) FrameClock.Alpha = 1f;

            return false;
        }

        private static void Level_UpdateCurrentLevel_Prefix(out int __state)
        {
            if (FPSMenuUI.IsOpen || FPSMenuUI.SuppressInputThisTick)
            {
                __state = Input.ignoreInput ? 2 : 1;
                Input.ignoreInput = true;
            }
            else
            {
                __state = 0;
            }
        }

        private static Exception Level_UpdateCurrentLevel_Finalizer(Exception __exception, int __state)
        {
            if (__state == 1) Input.ignoreInput = false;
            else if (__state == 2) Input.ignoreInput = true;
            return __exception;
        }

        private struct RunDrawState
        {
            public bool Guarded;
            public Recording SavedRecording;
            public Random SavedRando;
            public bool SavedPauseMat;
            public float SavedPauseFade;
            public float SavedPauseDim;
        }

        private static void MonoMain_RunDraw_Prefix(out RunDrawState __state)
        {
            __state = default(RunDrawState);
            FrameClock.RecordDrawFrame();

            if (!FPSConfig.Enabled || !MonoMain.started || NetworkDebugger.enabled)
                return;

            if (!FrameClock.IsLogicDrawFrame)
            {
                __state.Guarded = true;

                // 1. Mantener animaciones SpriteMap a 60 Hz exactos
                Graphics.frameFlipFlop = !Graphics.frameFlipFlop;

                // 2. Evitar saturar el buffer de Highlights/Replays
                if (Recorder.currentRecording != null)
                {
                    __state.SavedRecording = Recorder.currentRecording;
                    Recorder.currentRecording = null;
                }

                // 3. Aislar RNG global en sub-frames
                __state.SavedRando = Rando.generator;
                Rando.generator = new Random(FrameClock.LogicTickSeed);

                // 4. Preservar fade/dim del shader de pausa
                if (_pauseMaterialField != null)
                {
                    var pm = _pauseMaterialField.GetValue(null) as MaterialPause;
                    if (pm != null)
                    {
                        __state.SavedPauseMat = true;
                        __state.SavedPauseFade = pm.fade;
                        __state.SavedPauseDim = pm.dim;
                    }
                }
            }
        }

        private static void MonoMain_RunDraw_Postfix()
        {
            FPSMenuUI.Draw();
        }

        private static Exception MonoMain_RunDraw_Finalizer(Exception __exception, RunDrawState __state)
        {
            if (__state.Guarded)
            {
                if (__state.SavedRecording != null)
                {
                    Recorder.currentRecording = __state.SavedRecording;
                }
                if (__state.SavedRando != null)
                {
                    Rando.generator = __state.SavedRando;
                }
                if (__state.SavedPauseMat && _pauseMaterialField != null)
                {
                    var pm = _pauseMaterialField.GetValue(null) as MaterialPause;
                    if (pm != null)
                    {
                        pm.fade = __state.SavedPauseFade;
                        pm.dim = __state.SavedPauseDim;
                    }
                }
            }

            FrameClock.IsLogicDrawFrame = false;
            return __exception;
        }

        private static void MonoMain_Draw_Postfix()
        {
            FrameClock.PaceFrame();
        }

        private static void Level_DrawCurrentLevel_Prefix()
        {
            InterpolationManager.ApplyInterpolation(FrameClock.Alpha);
        }

        private static Exception Level_DrawCurrentLevel_Finalizer(Exception __exception)
        {
            InterpolationManager.RestoreExactState();
            return __exception;
        }

        private static void Resolution_Apply_Prefix()
        {
            if (!FPSConfig.Enabled)
                return;

            GraphicsDeviceManager gdm = FrameClock.GetGraphicsDeviceManager();
            if (gdm != null)
            {
                gdm.SynchronizeWithVerticalRetrace = FPSConfig.VSync;
            }
        }

        private static void Resolution_Apply_Postfix()
        {
            FrameClock.ApplySnapSetting();
        }

        private static void MonoMain_KillEverything_Prefix()
        {
            FrameClock.Shutdown();
        }
    }
}
