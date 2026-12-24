using System;
using System.Diagnostics;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using DuckGame;
using Microsoft.Xna.Framework;

namespace UnlockFPS
{
    internal static class FrameClock
    {
        public const double FixedDt = 1.0 / 60.0;
        public const double MaxFrameDt = 0.1;

        public static double Accumulator;
        public static float Alpha;
        public static bool IsLogicDrawFrame = true;
        public static int LogicTickCounter;
        public static int LogicTickSeed = 1337;

        public static int CurrentUPS = 60;
        public static int CurrentFPS = 60;

        private static readonly double InvFreq = 1.0 / (double)Stopwatch.Frequency;
        private static long _lastUpdateStamp;
        private static long _nextFrameStamp;
        private static long _meterWindowStart;
        private static int _meterUpsCount;
        private static int _meterFpsCount;
        private static bool _timerPeriodSet;
        private static FieldInfo _monoGraphicsField;
        private static FieldInfo _resDeviceField;

        [DllImport("winmm.dll", EntryPoint = "timeBeginPeriod")]
        private static extern uint TimeBeginPeriod(uint uPeriod);

        [DllImport("winmm.dll", EntryPoint = "timeEndPeriod")]
        private static extern uint TimeEndPeriod(uint uPeriod);

        public static void Initialize()
        {
            if (!_timerPeriodSet)
            {
                try
                {
                    TimeBeginPeriod(1u);
                    _timerPeriodSet = true;
                }
                catch
                {
                }
            }

            _monoGraphicsField = typeof(MonoMain).GetField("graphics", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            _resDeviceField = typeof(Resolution).GetField("_device", BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
            _meterWindowStart = Stopwatch.GetTimestamp();
            ResetClocks();
        }

        public static void Shutdown()
        {
            if (_timerPeriodSet)
            {
                try
                {
                    TimeEndPeriod(1u);
                }
                catch
                {
                }
                _timerPeriodSet = false;
            }
        }

        public static void ResetClocks()
        {
            long now = Stopwatch.GetTimestamp();
            _lastUpdateStamp = now;
            _nextFrameStamp = now;
            Accumulator = 0.0;
            Alpha = 1f;
            IsLogicDrawFrame = true;
        }

        public static void RecordLogicTick()
        {
            _meterUpsCount++;
            UpdateMeters();
        }

        public static void RecordDrawFrame()
        {
            _meterFpsCount++;
            UpdateMeters();
        }

        private static void UpdateMeters()
        {
            long now = Stopwatch.GetTimestamp();
            double elapsed = (double)(now - _meterWindowStart) * InvFreq;
            if (elapsed >= 0.5)
            {
                CurrentUPS = (int)Math.Round(_meterUpsCount / elapsed);
                CurrentFPS = (int)Math.Round(_meterFpsCount / elapsed);
                _meterUpsCount = 0;
                _meterFpsCount = 0;
                _meterWindowStart = now;
            }
        }

        public static double SampleDeltaSeconds()
        {
            long now = Stopwatch.GetTimestamp();
            if (_lastUpdateStamp == 0L)
            {
                _lastUpdateStamp = now;
                return FixedDt;
            }

            double dt = (double)(now - _lastUpdateStamp) * InvFreq;
            _lastUpdateStamp = now;

            if (dt < 0.0) dt = 0.0;
            if (dt > MaxFrameDt) dt = MaxFrameDt;
            return dt;
        }

        public static void PaceFrame()
        {
            if (!FPSConfig.Enabled || FPSConfig.VSync || FPSConfig.TargetFPS <= 0)
            {
                _nextFrameStamp = Stopwatch.GetTimestamp();
                return;
            }

            long ticksPerFrame = (long)((double)Stopwatch.Frequency / (double)FPSConfig.TargetFPS);
            if (ticksPerFrame <= 0L)
                return;

            long now = Stopwatch.GetTimestamp();
            if (_nextFrameStamp == 0L || now - _nextFrameStamp > ticksPerFrame * 4L)
            {
                _nextFrameStamp = now + ticksPerFrame;
                return;
            }

            long target = _nextFrameStamp;
            long remaining = target - now;

            long sleepMargin = (long)(0.002 * (double)Stopwatch.Frequency);
            while (remaining > sleepMargin)
            {
                Thread.Sleep(1);
                now = Stopwatch.GetTimestamp();
                remaining = target - now;
            }

            while (now < target)
            {
                Thread.SpinWait(20);
                now = Stopwatch.GetTimestamp();
            }

            _nextFrameStamp = target + ticksPerFrame;
            if (_nextFrameStamp < now - ticksPerFrame)
            {
                _nextFrameStamp = now + ticksPerFrame;
            }
        }

        public static GraphicsDeviceManager GetGraphicsDeviceManager()
        {
            if (MonoMain.instance != null && _monoGraphicsField != null)
            {
                var gdm = _monoGraphicsField.GetValue(MonoMain.instance) as GraphicsDeviceManager;
                if (gdm != null) return gdm;
            }
            if (_resDeviceField != null)
            {
                return _resDeviceField.GetValue(null) as GraphicsDeviceManager;
            }
            return null;
        }

        public static void ApplyGraphicsSettings(bool applyDeviceChanges = true)
        {
            try
            {
                if (MonoMain.instance == null)
                    return;

                MonoMain.instance.IsFixedTimeStep = !FPSConfig.Enabled;

                GraphicsDeviceManager gdm = GetGraphicsDeviceManager();
                if (gdm != null)
                {
                    bool wantVsync = !FPSConfig.Enabled || FPSConfig.VSync;
                    if (gdm.SynchronizeWithVerticalRetrace != wantVsync)
                    {
                        gdm.SynchronizeWithVerticalRetrace = wantVsync;
                        if (applyDeviceChanges)
                        {
                            gdm.ApplyChanges();
                        }
                    }
                }

                ApplySnapSetting();
                ResetClocks();
            }
            catch (Exception ex)
            {
                DevConsole.Log("|DGRED|[UnlockFPS] Error aplicando configuracion grafica: " + ex.Message);
            }
        }

        public static void ApplySnapSetting()
        {
            if (FPSConfig.Enabled && FPSConfig.Interpolation && FPSConfig.SmoothSubpixel)
            {
                Graphics.snap = 64f;
            }
            else
            {
                if (Graphics._screenBufferTarget != null && Graphics._screenBufferTarget.width < 400)
                    Graphics.snap = 1f;
                else if (Graphics._screenBufferTarget != null && Graphics._screenBufferTarget.width < 800)
                    Graphics.snap = 2f;
                else
                    Graphics.snap = 4f;
            }
        }
    }
}
