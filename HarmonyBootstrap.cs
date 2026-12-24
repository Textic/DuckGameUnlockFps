using System;
using DuckGame;
using HarmonyLib;

namespace UnlockFPS
{
    internal static class HarmonyBootstrap
    {
        private static Harmony _harmony;

        public static void Install()
        {
            if (_harmony != null)
                return;

            FrameClock.Initialize();
            InterpolationManager.Initialize();
            FPSMenuUI.Initialize();

            _harmony = new Harmony("com.textic.duckgame.unlockfps");
            LoopPatches.Apply(_harmony);
            DrawSideEffectPatches.Apply(_harmony);
        }
    }
}
