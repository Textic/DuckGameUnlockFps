using System;
using System.Collections.Generic;
using DuckGame;
using HarmonyLib;

namespace UnlockFPS
{
    internal static class InterpolationManager
    {
        private const float MaxThingTeleportDistSq = 48f * 48f;
        private const float MaxBulletTeleportDistSq = 96f * 96f;
        private const float MaxCamTeleportDistSq = 96f * 96f;
        private const float MaxCamZoomDelta = 64f;
        private const float HiddenPoolYLimit = 3500f;
        private const float TwoPi = 6.2831853f;
        private const float Pi = 3.14159265f;

        private struct ThingPrev
        {
            public Vec2 Position;
            public float Angle;
            public float Z;
            public sbyte OffDir;
            public sbyte OwnerOffDir;
            public Thing Owner;
            public int SeenTick;
        }

        private struct ThingRestore
        {
            public Thing Thing;
            public Vec2 Position;
            public float Angle;
            public float Z;
        }

        private struct BulletPrev
        {
            public Vec2 DrawStart;
            public Vec2 DrawEnd;
            public int SeenTick;
        }

        private struct BulletRestore
        {
            public Bullet Bullet;
            public Vec2 DrawStart;
            public Vec2 DrawEnd;
        }

        private struct CamPrev
        {
            public Vec2 Position;
            public Vec2 Size;
            public int SeenTick;
        }

        private struct CamRestore
        {
            public Camera Camera;
            public Vec2 Position;
            public Vec2 Size;
        }

        private struct ZonePrev
        {
            public float Scroll;
            public int SeenTick;
        }

        private struct ZoneRestore
        {
            public ParallaxZone Zone;
            public float Scroll;
        }

        private static readonly Dictionary<Thing, ThingPrev> _prevThings = new Dictionary<Thing, ThingPrev>(512);
        private static readonly List<ThingRestore> _restoreThings = new List<ThingRestore>(512);
        private static readonly List<Thing> _pruneThings = new List<Thing>(128);

        private static readonly Dictionary<Bullet, BulletPrev> _prevBullets = new Dictionary<Bullet, BulletPrev>(64);
        private static readonly List<BulletRestore> _restoreBullets = new List<BulletRestore>(64);
        private static readonly List<Bullet> _pruneBullets = new List<Bullet>(32);

        private static readonly Dictionary<Camera, CamPrev> _prevCams = new Dictionary<Camera, CamPrev>(16);
        private static readonly List<CamRestore> _restoreCams = new List<CamRestore>(16);
        private static readonly HashSet<Camera> _uniqueCams = new HashSet<Camera>();

        private static readonly Dictionary<ParallaxZone, ZonePrev> _prevZones = new Dictionary<ParallaxZone, ZonePrev>(64);
        private static readonly List<ZoneRestore> _restoreZones = new List<ZoneRestore>(64);

        private static AccessTools.FieldRef<Bullet, Vec2> _bulletDrawEndRef;
        private static AccessTools.FieldRef<ParallaxBackground, Dictionary<int, ParallaxZone>> _parallaxZonesRef;

        private static Level _lastLevel;
        private static int _captureTick;
        private static bool _hasCapture;
        private static bool _applied;

        public static void Initialize()
        {
            try
            {
                _bulletDrawEndRef = AccessTools.FieldRefAccess<Bullet, Vec2>("drawEnd");
            }
            catch
            {
            }

            try
            {
                _parallaxZonesRef = AccessTools.FieldRefAccess<ParallaxBackground, Dictionary<int, ParallaxZone>>("_zones");
            }
            catch
            {
            }
        }

        public static void Clear()
        {
            _prevThings.Clear();
            _restoreThings.Clear();
            _prevBullets.Clear();
            _restoreBullets.Clear();
            _prevCams.Clear();
            _restoreCams.Clear();
            _prevZones.Clear();
            _restoreZones.Clear();
            _hasCapture = false;
            _applied = false;
        }

        private static bool CanInterpolateCurrentLevel(Level level)
        {
            if (!FPSConfig.Enabled || !FPSConfig.Interpolation)
                return false;
            if (!MonoMain.started || level == null || NetworkDebugger.enabled)
                return false;
            if (MonoMain.shouldPauseGameplay || VirtualTransition.doingVirtualTransition)
                return false;
            if (level is Editor)
                return false;
            return true;
        }

        private static bool ShouldTrackThing(Thing t)
        {
            if (t == null || !t.visible)
                return false;
            if (t is IDontMove)
                return false;
            if (t is UIComponent || t is ContextMenu || t is Block || t is BackgroundTile ||
                t is AutoPlatform || t is WireTileset || t is PipeTileset || t is FunBeam)
                return false;
            return true;
        }

        private static void CollectCameras(Level level)
        {
            _uniqueCams.Clear();
            if (level.camera != null) _uniqueCams.Add(level.camera);
            if (Layer.Game != null && Layer.Game.camera != null) _uniqueCams.Add(Layer.Game.camera);
            if (Layer.Background != null && Layer.Background.camera != null) _uniqueCams.Add(Layer.Background.camera);
            if (Layer.Blocks != null && Layer.Blocks.camera != null) _uniqueCams.Add(Layer.Blocks.camera);
            if (Layer.Foreground != null && Layer.Foreground.camera != null) _uniqueCams.Add(Layer.Foreground.camera);
            if (Layer.Glow != null && Layer.Glow.camera != null) _uniqueCams.Add(Layer.Glow.camera);
            if (Layer.Lighting != null && Layer.Lighting.camera != null) _uniqueCams.Add(Layer.Lighting.camera);
        }

        public static void CapturePreUpdateState()
        {
            Level level = Level.activeLevel;
            if (level != _lastLevel)
            {
                Clear();
                _lastLevel = level;
            }

            if (!CanInterpolateCurrentLevel(level))
            {
                _hasCapture = false;
                return;
            }

            _captureTick++;

            // 1. Capturar camaras
            CollectCameras(level);
            foreach (Camera cam in _uniqueCams)
            {
                _prevCams[cam] = new CamPrev
                {
                    Position = cam.position,
                    Size = cam.size,
                    SeenTick = _captureTick
                };
            }

            // 2. Capturar entidades dinamicas, balas y zonas de parallax
            if (level.things != null)
            {
                foreach (Thing t in level.things.updateList)
                {
                    if (t is ParallaxBackground)
                    {
                        var pb = (ParallaxBackground)t;
                        _prevThings[pb] = new ThingPrev
                        {
                            Position = pb.position,
                            Angle = pb._angle,
                            Z = pb.z,
                            OffDir = pb.offDir,
                            SeenTick = _captureTick
                        };

                        if (_parallaxZonesRef != null)
                        {
                            Dictionary<int, ParallaxZone> zones = _parallaxZonesRef(pb);
                            if (zones != null)
                            {
                                foreach (var kv in zones)
                                {
                                    ParallaxZone z = kv.Value;
                                    if (z != null)
                                    {
                                        _prevZones[z] = new ZonePrev
                                        {
                                            Scroll = z.scroll,
                                            SeenTick = _captureTick
                                        };
                                    }
                                }
                            }
                        }
                        continue;
                    }

                    if (t is Bullet)
                    {
                        var b = (Bullet)t;
                        if (_bulletDrawEndRef != null)
                        {
                            _prevBullets[b] = new BulletPrev
                            {
                                DrawStart = b.drawStart,
                                DrawEnd = _bulletDrawEndRef(b),
                                SeenTick = _captureTick
                            };
                        }
                        continue;
                    }

                    if (!ShouldTrackThing(t))
                        continue;

                    Thing owner = t.owner;
                    _prevThings[t] = new ThingPrev
                    {
                        Position = t.position,
                        Angle = t._angle,
                        Z = t.z,
                        OffDir = t.offDir,
                        Owner = owner,
                        OwnerOffDir = (owner != null) ? owner.offDir : (sbyte)0,
                        SeenTick = _captureTick
                    };
                }
            }

            // Podar referencias viejas cada 60 ticks (~1 segundo) para evitar crecimiento
            if ((_captureTick & 63) == 0)
            {
                PruneStaleEntries();
            }

            _hasCapture = true;
        }

        private static void PruneStaleEntries()
        {
            _pruneThings.Clear();
            foreach (var kv in _prevThings)
            {
                if (kv.Value.SeenTick != _captureTick)
                    _pruneThings.Add(kv.Key);
            }
            for (int i = 0; i < _pruneThings.Count; i++)
                _prevThings.Remove(_pruneThings[i]);

            _pruneBullets.Clear();
            foreach (var kv in _prevBullets)
            {
                if (kv.Value.SeenTick != _captureTick)
                    _pruneBullets.Add(kv.Key);
            }
            for (int i = 0; i < _pruneBullets.Count; i++)
                _prevBullets.Remove(_pruneBullets[i]);
        }

        public static void ApplyInterpolation(float alpha)
        {
            _applied = false;
            Level level = Level.activeLevel;
            if (!_hasCapture || level != _lastLevel || !CanInterpolateCurrentLevel(level))
                return;

            if (alpha < 0f) alpha = 0f;
            if (alpha > 1f) alpha = 1f;

            // Aplicar suavizado sub-pixel
            FrameClock.ApplySnapSetting();

            // 1. Interpolar camaras
            _restoreCams.Clear();
            CollectCameras(level);
            foreach (Camera cam in _uniqueCams)
            {
                CamPrev prev;
                if (!_prevCams.TryGetValue(cam, out prev) || prev.SeenTick != _captureTick)
                    continue;

                Vec2 curPos = cam.position;
                Vec2 curSize = cam.size;

                float dx = curPos.x - prev.Position.x;
                float dy = curPos.y - prev.Position.y;
                if (dx * dx + dy * dy > MaxCamTeleportDistSq)
                    continue;
                if (Math.Abs(curSize.x - prev.Size.x) > MaxCamZoomDelta || Math.Abs(curSize.y - prev.Size.y) > MaxCamZoomDelta)
                    continue;

                if (dx == 0f && dy == 0f && curSize.x == prev.Size.x && curSize.y == prev.Size.y)
                    continue;

                _restoreCams.Add(new CamRestore { Camera = cam, Position = curPos, Size = curSize });

                cam.position = new Vec2(
                    prev.Position.x + dx * alpha,
                    prev.Position.y + dy * alpha);
                cam.size = new Vec2(
                    prev.Size.x + (curSize.x - prev.Size.x) * alpha,
                    prev.Size.y + (curSize.y - prev.Size.y) * alpha);
            }

            // 2. Interpolar entidades dinamicas y parallax
            _restoreThings.Clear();
            _restoreZones.Clear();
            _restoreBullets.Clear();

            if (level.things != null)
            {
                foreach (Thing t in level.things.updateList)
                {
                    if (t is ParallaxBackground)
                    {
                        var pb = (ParallaxBackground)t;
                        ThingPrev prevPb;
                        if (_prevThings.TryGetValue(pb, out prevPb) && prevPb.SeenTick == _captureTick)
                        {
                            Vec2 curPos = pb.position;
                            float dx = curPos.x - prevPb.Position.x;
                            float dy = curPos.y - prevPb.Position.y;
                            if ((dx != 0f || dy != 0f) && dx * dx + dy * dy <= MaxCamTeleportDistSq)
                            {
                                _restoreThings.Add(new ThingRestore { Thing = pb, Position = curPos, Angle = pb._angle, Z = pb.z });
                                pb.position = new Vec2(prevPb.Position.x + dx * alpha, prevPb.Position.y + dy * alpha);
                            }
                        }

                        if (_parallaxZonesRef != null)
                        {
                            Dictionary<int, ParallaxZone> zones = _parallaxZonesRef(pb);
                            if (zones != null)
                            {
                                foreach (var kv in zones)
                                {
                                    ParallaxZone z = kv.Value;
                                    ZonePrev prevZ;
                                    if (z != null && _prevZones.TryGetValue(z, out prevZ) && prevZ.SeenTick == _captureTick)
                                    {
                                        float ds = z.scroll - prevZ.Scroll;
                                        if (ds != 0f && Math.Abs(ds) < 64f)
                                        {
                                            _restoreZones.Add(new ZoneRestore { Zone = z, Scroll = z.scroll });
                                            z.scroll = prevZ.Scroll + ds * alpha;
                                        }
                                    }
                                }
                            }
                        }
                        continue;
                    }

                    if (t is Bullet)
                    {
                        var b = (Bullet)t;
                        BulletPrev prevB;
                        if (_bulletDrawEndRef != null && _prevBullets.TryGetValue(b, out prevB) && prevB.SeenTick == _captureTick)
                        {
                            Vec2 curStart = b.drawStart;
                            Vec2 curEnd = _bulletDrawEndRef(b);
                            float dx = curEnd.x - prevB.DrawEnd.x;
                            float dy = curEnd.y - prevB.DrawEnd.y;
                            if (dx * dx + dy * dy <= MaxBulletTeleportDistSq)
                            {
                                _restoreBullets.Add(new BulletRestore { Bullet = b, DrawStart = curStart, DrawEnd = curEnd });
                                b.drawStart = new Vec2(
                                    prevB.DrawStart.x + (curStart.x - prevB.DrawStart.x) * alpha,
                                    prevB.DrawStart.y + (curStart.y - prevB.DrawStart.y) * alpha);
                                _bulletDrawEndRef(b) = new Vec2(
                                    prevB.DrawEnd.x + dx * alpha,
                                    prevB.DrawEnd.y + dy * alpha);
                            }
                        }
                        continue;
                    }

                    if (!ShouldTrackThing(t))
                        continue;

                    ThingPrev prev;
                    if (!_prevThings.TryGetValue(t, out prev) || prev.SeenTick != _captureTick)
                        continue;

                    Vec2 cur = t.position;
                    float curAng = t._angle;
                    float curZ = t.z;

                    // Guardia anti-pool / anti-teletransporte / cambio de propietario o giro rapido
                    if (Math.Abs(cur.y) > HiddenPoolYLimit || Math.Abs(prev.Position.y) > HiddenPoolYLimit)
                        continue;

                    Thing owner = t.owner;
                    if (owner != prev.Owner)
                        continue;
                    if (owner != null && owner.offDir != prev.OwnerOffDir)
                        continue;
                    if (t.offDir != prev.OffDir && (t is Holdable || t is Equipment))
                        continue;

                    float dpx = cur.x - prev.Position.x;
                    float dpy = cur.y - prev.Position.y;
                    float distSq = dpx * dpx + dpy * dpy;
                    if (distSq > MaxThingTeleportDistSq)
                        continue;

                    float dz = curZ - prev.Z;
                    float dAng = ShortestAngleDelta(prev.Angle, curAng);

                    if (dpx == 0f && dpy == 0f && dAng == 0f && dz == 0f)
                        continue;

                    _restoreThings.Add(new ThingRestore
                    {
                        Thing = t,
                        Position = cur,
                        Angle = curAng,
                        Z = curZ
                    });

                    t.position = new Vec2(prev.Position.x + dpx * alpha, prev.Position.y + dpy * alpha);
                    t._angle = prev.Angle + dAng * alpha;
                    if (dz != 0f)
                        t.z = prev.Z + dz * alpha;
                }
            }

            _applied = true;
        }

        public static void RestoreExactState()
        {
            if (!_applied)
                return;

            for (int i = 0; i < _restoreThings.Count; i++)
            {
                ThingRestore r = _restoreThings[i];
                r.Thing.position = r.Position;
                r.Thing._angle = r.Angle;
                r.Thing.z = r.Z;
            }
            _restoreThings.Clear();

            if (_bulletDrawEndRef != null)
            {
                for (int i = 0; i < _restoreBullets.Count; i++)
                {
                    BulletRestore r = _restoreBullets[i];
                    r.Bullet.drawStart = r.DrawStart;
                    _bulletDrawEndRef(r.Bullet) = r.DrawEnd;
                }
            }
            _restoreBullets.Clear();

            for (int i = 0; i < _restoreZones.Count; i++)
            {
                ZoneRestore r = _restoreZones[i];
                r.Zone.scroll = r.Scroll;
            }
            _restoreZones.Clear();

            for (int i = 0; i < _restoreCams.Count; i++)
            {
                CamRestore r = _restoreCams[i];
                r.Camera.position = r.Position;
                r.Camera.size = r.Size;
            }
            _restoreCams.Clear();

            _applied = false;
        }

        private static float ShortestAngleDelta(float from, float to)
        {
            float diff = (to - from) % TwoPi;
            if (diff > Pi) diff -= TwoPi;
            else if (diff < -Pi) diff += TwoPi;
            return diff;
        }
    }
}
