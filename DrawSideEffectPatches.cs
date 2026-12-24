using System;
using System.Collections.Generic;
using System.Reflection;
using DuckGame;
using HarmonyLib;

namespace UnlockFPS
{
    internal static class DrawSideEffectPatches
    {
        private static AccessTools.FieldRef<Layer, float> _layerDarken;
        private static AccessTools.FieldRef<ParallaxZone, List<Sprite>> _pzSprites;
        private static AccessTools.FieldRef<ParallaxZone, List<Thing>> _pzThings;
        private static AccessTools.FieldRef<ParallaxZone, int> _pzYpos;
        private static AccessTools.FieldRef<ExplosionPart, float> _expWait;
        private static AccessTools.FieldRef<HotnessAnimation, float> _hotWait;
        private static AccessTools.FieldRef<HotnessAnimation, bool> _hotReady;
        private static AccessTools.FieldRef<HotnessAnimation, List<int>> _hotCool;
        private static AccessTools.FieldRef<HotnessAnimation, List<float>> _hotUpScale;
        private static AccessTools.FieldRef<GameLevel, float> _glInfoSlide;
        private static AccessTools.FieldRef<GameLevel, float> _glInfoWait;
        private static AccessTools.FieldRef<GameMode, long> _gmFrames;
        private static AccessTools.FieldRef<GameMode, float> _gmPulse;
        private static AccessTools.FieldRef<Duck, Vec2> _duckStickLerp;
        private static AccessTools.FieldRef<Duck, Vec2> _duckStickSlowLerp;
        private static AccessTools.FieldRef<Holster, float> _holsterSway;
        private static AccessTools.FieldRef<Holster, float> _holsterSwayVel;
        private static AccessTools.FieldRef<ItemSpawner, float> _spawnerBob;
        private static AccessTools.FieldRef<TeamHat, float> _hatFade;
        private static AccessTools.FieldRef<TeamHat, float> _hatGlow;
        private static AccessTools.FieldRef<TeamHat, Sprite> _hatSpecialSprite;
        private static AccessTools.FieldRef<TeamSelect2, float> _tsTimeoutFade;
        private static AccessTools.FieldRef<TeamSelect2, float> _tsTopScroll;
        private static AccessTools.FieldRef<PineTree, float> _pineShiftTime;
        private static AccessTools.FieldRef<ConnectingScreen, float> _connDots;
        private static AccessTools.FieldRef<JoinServer, float> _joinDots;
        private static AccessTools.FieldRef<DisconnectFromGame, float> _discDots;
        private static AccessTools.FieldRef<RockIntro, float> _rockRotter;

        private static bool ShouldGuardSubFrame()
        {
            return FPSConfig.Enabled && MonoMain.started && !FrameClock.IsLogicDrawFrame && !NetworkDebugger.enabled;
        }

        public static void Apply(Harmony harmony)
        {
            TryPatch(harmony, "Layer.Begin", () =>
            {
                _layerDarken = AccessTools.FieldRefAccess<Layer, float>("_darken");
                harmony.Patch(
                    AccessTools.Method(typeof(Layer), "Begin", new[] { typeof(bool), typeof(bool) }),
                    prefix: new HarmonyMethod(typeof(DrawSideEffectPatches), "Layer_Begin_Prefix"),
                    postfix: new HarmonyMethod(typeof(DrawSideEffectPatches), "Layer_Begin_Postfix"));
            });

            TryPatch(harmony, "ParallaxZone.RenderSprites", () =>
            {
                _pzSprites = AccessTools.FieldRefAccess<ParallaxZone, List<Sprite>>("_sprites");
                _pzThings = AccessTools.FieldRefAccess<ParallaxZone, List<Thing>>("_things");
                _pzYpos = AccessTools.FieldRefAccess<ParallaxZone, int>("_ypos");
                harmony.Patch(
                    AccessTools.Method(typeof(ParallaxZone), "RenderSprites", new[] { typeof(Vec2) }),
                    prefix: new HarmonyMethod(typeof(DrawSideEffectPatches), "ParallaxZone_RenderSprites_Prefix"));
            });

            TryPatch(harmony, "ContextBackgroundTile.Draw", () =>
            {
                harmony.Patch(
                    AccessTools.Method(typeof(ContextBackgroundTile), "Draw"),
                    prefix: new HarmonyMethod(typeof(DrawSideEffectPatches), "ContextBackgroundTile_Draw_Prefix"),
                    finalizer: new HarmonyMethod(typeof(DrawSideEffectPatches), "ContextBackgroundTile_Draw_Finalizer"));
            });

            TryPatch(harmony, "ExplosionPart.Draw", () =>
            {
                _expWait = AccessTools.FieldRefAccess<ExplosionPart, float>("_wait");
                harmony.Patch(
                    AccessTools.Method(typeof(ExplosionPart), "Draw"),
                    prefix: new HarmonyMethod(typeof(DrawSideEffectPatches), "ExplosionPart_Draw_Prefix"),
                    postfix: new HarmonyMethod(typeof(DrawSideEffectPatches), "ExplosionPart_Draw_Postfix"));
            });

            TryPatch(harmony, "HotnessAnimation.Draw", () =>
            {
                _hotWait = AccessTools.FieldRefAccess<HotnessAnimation, float>("_wait");
                _hotReady = AccessTools.FieldRefAccess<HotnessAnimation, bool>("_readyToTalk");
                _hotCool = AccessTools.FieldRefAccess<HotnessAnimation, List<int>>("_cool");
                _hotUpScale = AccessTools.FieldRefAccess<HotnessAnimation, List<float>>("_upScale");
                harmony.Patch(
                    AccessTools.Method(typeof(HotnessAnimation), "Draw"),
                    prefix: new HarmonyMethod(typeof(DrawSideEffectPatches), "HotnessAnimation_Draw_Prefix"),
                    postfix: new HarmonyMethod(typeof(DrawSideEffectPatches), "HotnessAnimation_Draw_Postfix"));
            });

            TryPatch(harmony, "GameLevel.PostDrawLayer", () =>
            {
                _glInfoSlide = AccessTools.FieldRefAccess<GameLevel, float>("_infoSlide");
                _glInfoWait = AccessTools.FieldRefAccess<GameLevel, float>("_infoWait");
                harmony.Patch(
                    AccessTools.Method(typeof(GameLevel), "PostDrawLayer", new[] { typeof(Layer) }),
                    prefix: new HarmonyMethod(typeof(DrawSideEffectPatches), "GameLevel_PostDrawLayer_Prefix"),
                    postfix: new HarmonyMethod(typeof(DrawSideEffectPatches), "GameLevel_PostDrawLayer_Postfix"));
            });

            TryPatch(harmony, "GameMode.PostDrawLayer", () =>
            {
                _gmFrames = AccessTools.FieldRefAccess<GameMode, long>("frames");
                _gmPulse = AccessTools.FieldRefAccess<GameMode, float>("_pulse");
                harmony.Patch(
                    AccessTools.Method(typeof(GameMode), "PostDrawLayer", new[] { typeof(Layer) }),
                    prefix: new HarmonyMethod(typeof(DrawSideEffectPatches), "GameMode_PostDrawLayer_Prefix"),
                    postfix: new HarmonyMethod(typeof(DrawSideEffectPatches), "GameMode_PostDrawLayer_Postfix"));
            });

            TryPatch(harmony, "Duck.Draw", () =>
            {
                _duckStickLerp = AccessTools.FieldRefAccess<Duck, Vec2>("_stickLerp");
                _duckStickSlowLerp = AccessTools.FieldRefAccess<Duck, Vec2>("_stickSlowLerp");
                harmony.Patch(
                    AccessTools.Method(typeof(Duck), "Draw"),
                    prefix: new HarmonyMethod(typeof(DrawSideEffectPatches), "Duck_Draw_Prefix"),
                    postfix: new HarmonyMethod(typeof(DrawSideEffectPatches), "Duck_Draw_Postfix"));
            });

            TryPatch(harmony, "Holster.Draw", () =>
            {
                _holsterSway = AccessTools.FieldRefAccess<Holster, float>("_chainSway");
                _holsterSwayVel = AccessTools.FieldRefAccess<Holster, float>("_chainSwayVel");
                harmony.Patch(
                    AccessTools.Method(typeof(Holster), "Draw"),
                    prefix: new HarmonyMethod(typeof(DrawSideEffectPatches), "Holster_Draw_Prefix"),
                    postfix: new HarmonyMethod(typeof(DrawSideEffectPatches), "Holster_Draw_Postfix"));
            });

            TryPatch(harmony, "ItemSpawner.Draw", () =>
            {
                _spawnerBob = AccessTools.FieldRefAccess<ItemSpawner, float>("_bob");
                harmony.Patch(
                    AccessTools.Method(typeof(ItemSpawner), "Draw"),
                    prefix: new HarmonyMethod(typeof(DrawSideEffectPatches), "ItemSpawner_Draw_Prefix"),
                    postfix: new HarmonyMethod(typeof(DrawSideEffectPatches), "ItemSpawner_Draw_Postfix"));
            });

            TryPatch(harmony, "TeamHat.Draw", () =>
            {
                _hatFade = AccessTools.FieldRefAccess<TeamHat, float>("_fade");
                _hatGlow = AccessTools.FieldRefAccess<TeamHat, float>("glow");
                _hatSpecialSprite = AccessTools.FieldRefAccess<TeamHat, Sprite>("_specialSprite");
                harmony.Patch(
                    AccessTools.Method(typeof(TeamHat), "Draw"),
                    prefix: new HarmonyMethod(typeof(DrawSideEffectPatches), "TeamHat_Draw_Prefix"),
                    postfix: new HarmonyMethod(typeof(DrawSideEffectPatches), "TeamHat_Draw_Postfix"));
            });

            TryPatch(harmony, "TeamSelect2.PostDrawLayer", () =>
            {
                _tsTimeoutFade = AccessTools.FieldRefAccess<TeamSelect2, float>("_timeoutFade");
                _tsTopScroll = AccessTools.FieldRefAccess<TeamSelect2, float>("_topScroll");
                harmony.Patch(
                    AccessTools.Method(typeof(TeamSelect2), "PostDrawLayer", new[] { typeof(Layer) }),
                    prefix: new HarmonyMethod(typeof(DrawSideEffectPatches), "TeamSelect2_PostDrawLayer_Prefix"),
                    postfix: new HarmonyMethod(typeof(DrawSideEffectPatches), "TeamSelect2_PostDrawLayer_Postfix"));
            });

            TryPatch(harmony, "PipeTileset.OnDrawLayer", () =>
            {
                harmony.Patch(
                    AccessTools.Method(typeof(PipeTileset), "OnDrawLayer", new[] { typeof(Layer) }),
                    prefix: new HarmonyMethod(typeof(DrawSideEffectPatches), "PipeTileset_OnDrawLayer_Prefix"),
                    postfix: new HarmonyMethod(typeof(DrawSideEffectPatches), "PipeTileset_OnDrawLayer_Postfix"));
            });

            TryPatch(harmony, "PineTree.Draw", () =>
            {
                _pineShiftTime = AccessTools.FieldRefAccess<PineTree, float>("shiftTime");
                harmony.Patch(
                    AccessTools.Method(typeof(PineTree), "Draw"),
                    prefix: new HarmonyMethod(typeof(DrawSideEffectPatches), "PineTree_Draw_Prefix"),
                    postfix: new HarmonyMethod(typeof(DrawSideEffectPatches), "PineTree_Draw_Postfix"));
            });

            TryPatch(harmony, "ChaingunBullet.Draw", () =>
            {
                harmony.Patch(
                    AccessTools.Method(typeof(ChaingunBullet), "Draw"),
                    prefix: new HarmonyMethod(typeof(DrawSideEffectPatches), "ChaingunBullet_Draw_Prefix"),
                    postfix: new HarmonyMethod(typeof(DrawSideEffectPatches), "ChaingunBullet_Draw_Postfix"));
            });

            TryPatch(harmony, "ConnectingScreen.Draw", () =>
            {
                _connDots = AccessTools.FieldRefAccess<ConnectingScreen, float>("_dots");
                harmony.Patch(
                    AccessTools.Method(typeof(ConnectingScreen), "Draw"),
                    prefix: new HarmonyMethod(typeof(DrawSideEffectPatches), "ConnectingScreen_Draw_Prefix"),
                    postfix: new HarmonyMethod(typeof(DrawSideEffectPatches), "ConnectingScreen_Draw_Postfix"));
            });

            TryPatch(harmony, "JoinServer.Draw", () =>
            {
                _joinDots = AccessTools.FieldRefAccess<JoinServer, float>("_dots");
                harmony.Patch(
                    AccessTools.Method(typeof(JoinServer), "Draw"),
                    prefix: new HarmonyMethod(typeof(DrawSideEffectPatches), "JoinServer_Draw_Prefix"),
                    postfix: new HarmonyMethod(typeof(DrawSideEffectPatches), "JoinServer_Draw_Postfix"));
            });

            TryPatch(harmony, "DisconnectFromGame.Draw", () =>
            {
                _discDots = AccessTools.FieldRefAccess<DisconnectFromGame, float>("_dots");
                harmony.Patch(
                    AccessTools.Method(typeof(DisconnectFromGame), "Draw"),
                    prefix: new HarmonyMethod(typeof(DrawSideEffectPatches), "DisconnectFromGame_Draw_Prefix"),
                    postfix: new HarmonyMethod(typeof(DrawSideEffectPatches), "DisconnectFromGame_Draw_Postfix"));
            });

            TryPatch(harmony, "RockIntro.PostDrawLayer", () =>
            {
                _rockRotter = AccessTools.FieldRefAccess<RockIntro, float>("rotter");
                harmony.Patch(
                    AccessTools.Method(typeof(RockIntro), "PostDrawLayer", new[] { typeof(Layer) }),
                    prefix: new HarmonyMethod(typeof(DrawSideEffectPatches), "RockIntro_PostDrawLayer_Prefix"),
                    postfix: new HarmonyMethod(typeof(DrawSideEffectPatches), "RockIntro_PostDrawLayer_Postfix"));
            });
        }

        private static void TryPatch(Harmony harmony, string name, Action patchAction)
        {
            try
            {
                patchAction();
            }
            catch (Exception ex)
            {
                DevConsole.Log("|DGYELLOW|[UnlockFPS] Optional patch warning (" + name + "): " + ex.Message);
            }
        }

        // --- Layer.Begin ---
        private static void Layer_Begin_Prefix(Layer __instance, out float __state)
        {
            __state = ShouldGuardSubFrame() ? _layerDarken(__instance) : float.NaN;
        }
        private static void Layer_Begin_Postfix(Layer __instance, float __state)
        {
            if (!float.IsNaN(__state))
                _layerDarken(__instance) = __state;
        }

        // --- ParallaxZone.RenderSprites (prevents calling Thing.Update() on interpolated sub-frames) ---
        private static bool ParallaxZone_RenderSprites_Prefix(ParallaxZone __instance, Vec2 position)
        {
            if (!ShouldGuardSubFrame())
                return true;

            float dep = 0.4f + (float)_pzYpos(__instance) * 0.01f;
            List<Sprite> sprites = _pzSprites(__instance);
            if (sprites != null)
            {
                for (int i = 0; i < sprites.Count; i++)
                {
                    Sprite s = sprites[i];
                    s.position += position;
                    s.position.x += __instance.scroll;
                    if (s.position.x < -200f * __instance.wrapMul)
                        s.position.x += 500f * __instance.wrapMul;
                    if (s.position.x > 450f * __instance.wrapMul)
                        s.position.x -= 500f * __instance.wrapMul;
                    s.depth = dep;
                    Graphics.Draw(s, s.x, s.y);
                    dep += 0.001f;
                    s.position.x -= __instance.scroll;
                    s.position -= position;
                }
            }

            List<Thing> things = _pzThings(__instance);
            if (things != null)
            {
                for (int i = 0; i < things.Count; i++)
                {
                    Thing s2 = things[i];
                    s2.position += position;
                    s2.position.x += __instance.scroll;
                    if (s2.position.x < -200f)
                        s2.position.x += 500f;
                    if (s2.position.x > 450f)
                        s2.position.x -= 500f;
                    s2.depth = dep;
                    // Skip s2.Update() on interpolated sub-frames
                    s2.Draw();
                    s2.position.x -= __instance.scroll;
                    s2.position -= position;
                }
            }

            return false;
        }

        // --- ContextBackgroundTile.Draw ---
        private static void ContextBackgroundTile_Draw_Prefix(out int __state)
        {
            if (ShouldGuardSubFrame())
            {
                __state = Input.ignoreInput ? 2 : 1;
                Input.ignoreInput = true;
            }
            else
            {
                __state = 0;
            }
        }
        private static Exception ContextBackgroundTile_Draw_Finalizer(Exception __exception, int __state)
        {
            if (__state == 1) Input.ignoreInput = false;
            else if (__state == 2) Input.ignoreInput = true;
            return __exception;
        }

        // --- ExplosionPart.Draw ---
        private static void ExplosionPart_Draw_Prefix(ExplosionPart __instance, out float __state)
        {
            __state = ShouldGuardSubFrame() ? _expWait(__instance) : float.NaN;
        }
        private static void ExplosionPart_Draw_Postfix(ExplosionPart __instance, float __state)
        {
            if (!float.IsNaN(__state))
                _expWait(__instance) = __state;
        }

        // --- HotnessAnimation.Draw ---
        private struct HotnessState
        {
            public bool Guarded;
            public float Wait;
            public bool Ready;
            public int[] Cool;
            public float[] UpScale;
        }
        private static void HotnessAnimation_Draw_Prefix(HotnessAnimation __instance, out HotnessState __state)
        {
            __state = default(HotnessState);
            if (ShouldGuardSubFrame())
            {
                __state.Guarded = true;
                __state.Wait = _hotWait(__instance);
                __state.Ready = _hotReady(__instance);
                List<int> cool = _hotCool(__instance);
                if (cool != null) __state.Cool = cool.ToArray();
                List<float> up = _hotUpScale(__instance);
                if (up != null) __state.UpScale = up.ToArray();
            }
        }
        private static void HotnessAnimation_Draw_Postfix(HotnessAnimation __instance, HotnessState __state)
        {
            if (!__state.Guarded) return;
            _hotWait(__instance) = __state.Wait;
            _hotReady(__instance) = __state.Ready;
            List<int> cool = _hotCool(__instance);
            if (cool != null && __state.Cool != null)
            {
                int n = Math.Min(cool.Count, __state.Cool.Length);
                for (int i = 0; i < n; i++) cool[i] = __state.Cool[i];
            }
            List<float> up = _hotUpScale(__instance);
            if (up != null && __state.UpScale != null)
            {
                int n = Math.Min(up.Count, __state.UpScale.Length);
                for (int i = 0; i < n; i++) up[i] = __state.UpScale[i];
            }
        }

        // --- GameLevel.PostDrawLayer ---
        private struct FloatPair { public bool Guarded; public float A; public float B; }
        private static void GameLevel_PostDrawLayer_Prefix(GameLevel __instance, out FloatPair __state)
        {
            if (ShouldGuardSubFrame())
                __state = new FloatPair { Guarded = true, A = _glInfoSlide(__instance), B = _glInfoWait(__instance) };
            else
                __state = default(FloatPair);
        }
        private static void GameLevel_PostDrawLayer_Postfix(GameLevel __instance, FloatPair __state)
        {
            if (!__state.Guarded) return;
            _glInfoSlide(__instance) = __state.A;
            _glInfoWait(__instance) = __state.B;
        }

        // --- GameMode.PostDrawLayer ---
        private struct GameModeState { public bool Guarded; public long Frames; public float Pulse; }
        private static void GameMode_PostDrawLayer_Prefix(GameMode __instance, out GameModeState __state)
        {
            if (ShouldGuardSubFrame())
                __state = new GameModeState { Guarded = true, Frames = _gmFrames(__instance), Pulse = _gmPulse(__instance) };
            else
                __state = default(GameModeState);
        }
        private static void GameMode_PostDrawLayer_Postfix(GameMode __instance, GameModeState __state)
        {
            if (!__state.Guarded) return;
            _gmFrames(__instance) = __state.Frames;
            _gmPulse(__instance) = __state.Pulse;
        }

        // --- Duck.Draw ---
        private struct DuckState { public bool Guarded; public Vec2 A; public Vec2 B; }
        private static void Duck_Draw_Prefix(Duck __instance, out DuckState __state)
        {
            if (ShouldGuardSubFrame())
                __state = new DuckState { Guarded = true, A = _duckStickLerp(__instance), B = _duckStickSlowLerp(__instance) };
            else
                __state = default(DuckState);
        }
        private static void Duck_Draw_Postfix(Duck __instance, DuckState __state)
        {
            if (!__state.Guarded) return;
            _duckStickLerp(__instance) = __state.A;
            _duckStickSlowLerp(__instance) = __state.B;
        }

        // --- Holster.Draw ---
        private static void Holster_Draw_Prefix(Holster __instance, out FloatPair __state)
        {
            if (ShouldGuardSubFrame())
                __state = new FloatPair { Guarded = true, A = _holsterSway(__instance), B = _holsterSwayVel(__instance) };
            else
                __state = default(FloatPair);
        }
        private static void Holster_Draw_Postfix(Holster __instance, FloatPair __state)
        {
            if (!__state.Guarded) return;
            _holsterSway(__instance) = __state.A;
            _holsterSwayVel(__instance) = __state.B;
        }

        // --- ItemSpawner.Draw ---
        private static void ItemSpawner_Draw_Prefix(ItemSpawner __instance, out float __state)
        {
            __state = ShouldGuardSubFrame() ? _spawnerBob(__instance) : float.NaN;
        }
        private static void ItemSpawner_Draw_Postfix(ItemSpawner __instance, float __state)
        {
            if (!float.IsNaN(__state))
                _spawnerBob(__instance) = __state;
        }

        // --- TeamHat.Draw ---
        private struct HatState { public bool Guarded; public float Fade; public float Glow; public float SpecialAng; }
        private static void TeamHat_Draw_Prefix(TeamHat __instance, out HatState __state)
        {
            if (ShouldGuardSubFrame())
            {
                Sprite sp = _hatSpecialSprite(__instance);
                __state = new HatState
                {
                    Guarded = true,
                    Fade = _hatFade(__instance),
                    Glow = _hatGlow(__instance),
                    SpecialAng = (sp != null) ? sp.angle : 0f
                };
            }
            else
                __state = default(HatState);
        }
        private static void TeamHat_Draw_Postfix(TeamHat __instance, HatState __state)
        {
            if (!__state.Guarded) return;
            _hatFade(__instance) = __state.Fade;
            _hatGlow(__instance) = __state.Glow;
            Sprite sp = _hatSpecialSprite(__instance);
            if (sp != null) sp.angle = __state.SpecialAng;
        }

        // --- TeamSelect2.PostDrawLayer ---
        private static void TeamSelect2_PostDrawLayer_Prefix(TeamSelect2 __instance, out FloatPair __state)
        {
            if (ShouldGuardSubFrame())
                __state = new FloatPair { Guarded = true, A = _tsTimeoutFade(__instance), B = _tsTopScroll(__instance) };
            else
                __state = default(FloatPair);
        }
        private static void TeamSelect2_PostDrawLayer_Postfix(TeamSelect2 __instance, FloatPair __state)
        {
            if (!__state.Guarded) return;
            _tsTimeoutFade(__instance) = __state.A;
            _tsTopScroll(__instance) = __state.B;
        }

        // --- PipeTileset.OnDrawLayer ---
        private static void PipeTileset_OnDrawLayer_Prefix(PipeTileset __instance, out FloatPair __state)
        {
            if (ShouldGuardSubFrame())
                __state = new FloatPair { Guarded = true, A = __instance._flapLerp, B = __instance._flap };
            else
                __state = default(FloatPair);
        }
        private static void PipeTileset_OnDrawLayer_Postfix(PipeTileset __instance, FloatPair __state)
        {
            if (!__state.Guarded) return;
            __instance._flapLerp = __state.A;
            __instance._flap = __state.B;
        }

        // --- PineTree.Draw ---
        private static void PineTree_Draw_Prefix(PineTree __instance, out FloatPair __state)
        {
            if (ShouldGuardSubFrame())
                __state = new FloatPair { Guarded = true, A = _pineShiftTime(__instance), B = __instance._vertPush };
            else
                __state = default(FloatPair);
        }
        private static void PineTree_Draw_Postfix(PineTree __instance, FloatPair __state)
        {
            if (!__state.Guarded) return;
            _pineShiftTime(__instance) = __state.A;
            __instance._vertPush = __state.B;
        }

        // --- ChaingunBullet.Draw ---
        private static void ChaingunBullet_Draw_Prefix(ChaingunBullet __instance, out FloatPair __state)
        {
            if (ShouldGuardSubFrame())
                __state = new FloatPair { Guarded = true, A = __instance.shake, B = __instance.waveSpeed };
            else
                __state = default(FloatPair);
        }
        private static void ChaingunBullet_Draw_Postfix(ChaingunBullet __instance, FloatPair __state)
        {
            if (!__state.Guarded) return;
            __instance.shake = __state.A;
            __instance.waveSpeed = __state.B;
        }

        // --- ConnectingScreen / JoinServer / DisconnectFromGame ---
        private static void ConnectingScreen_Draw_Prefix(ConnectingScreen __instance, out float __state)
        {
            __state = ShouldGuardSubFrame() ? _connDots(__instance) : float.NaN;
        }
        private static void ConnectingScreen_Draw_Postfix(ConnectingScreen __instance, float __state)
        {
            if (!float.IsNaN(__state)) _connDots(__instance) = __state;
        }

        private static void JoinServer_Draw_Prefix(JoinServer __instance, out float __state)
        {
            __state = ShouldGuardSubFrame() ? _joinDots(__instance) : float.NaN;
        }
        private static void JoinServer_Draw_Postfix(JoinServer __instance, float __state)
        {
            if (!float.IsNaN(__state)) _joinDots(__instance) = __state;
        }

        private static void DisconnectFromGame_Draw_Prefix(DisconnectFromGame __instance, out float __state)
        {
            __state = ShouldGuardSubFrame() ? _discDots(__instance) : float.NaN;
        }
        private static void DisconnectFromGame_Draw_Postfix(DisconnectFromGame __instance, float __state)
        {
            if (!float.IsNaN(__state)) _discDots(__instance) = __state;
        }

        // --- RockIntro.PostDrawLayer ---
        private static void RockIntro_PostDrawLayer_Prefix(RockIntro __instance, out float __state)
        {
            __state = ShouldGuardSubFrame() ? _rockRotter(__instance) : float.NaN;
        }
        private static void RockIntro_PostDrawLayer_Postfix(RockIntro __instance, float __state)
        {
            if (!float.IsNaN(__state)) _rockRotter(__instance) = __state;
        }
    }
}

