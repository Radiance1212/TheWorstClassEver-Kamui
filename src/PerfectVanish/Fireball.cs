using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEngine;

namespace PerfectVanish
{
    /// <summary>
    /// Prototype fire-style skill. Uses a red sphere as the projectile and a short-lived
    /// particle cloud as the explosion; both are placeholders until the real bubblegum model
    /// and smoke item FX are wired in.
    /// </summary>
    internal static class Fireball
    {
        public const int SpawnFxId = 990020;
        public const int BurstFxId = 990021;
        public const int SoundFxId = 990022;
        public const int RequestId = 990023;
        public const int StunFxId = 990024;
        public const int NativeSmokeFxId = 100001;

        private const float SphereRadius = 0.28f;
        private static float _nextCast;
        private static int _nativeBubbleFxId = -1;
        private static int _balloonUnitId = -1;
        private static AudioClip _explosionClip;
        private static bool _explosionTried;
        private static readonly Dictionary<ulong, BalloonComponent> _activeBalloons = new Dictionary<ulong, BalloonComponent>();
        private static readonly Dictionary<ulong, float> _nextCastByUid = new Dictionary<ulong, float>();

        public static bool CanCast
        {
            get { return ModConfig.Enabled.Value && Time.unscaledTime >= _nextCast; }
        }

        public static void Cast()
        {
            if (!ModConfig.Enabled.Value) return;

            var player = UnitManager.Instance != null ? UnitManager.Instance.localPlayer : null;
            if (player == null)
            {
                Hud.Toast("Fireball: not in a room");
                return;
            }

            if (Time.unscaledTime < _nextCast)
            {
                Hud.Toast($"Fireball CD {(_nextCast - Time.unscaledTime):F1}s");
                return;
            }

            Vector3 dir = GetAimDirection(player);
            Vector3 spawn = player.Position + Vector3.up * 1.15f + dir * 0.6f;
            _nextCast = Time.unscaledTime + Mathf.Max(0.5f, ModConfig.FireballCooldown.Value);

            if (!NetManager.Instance.IsHost())
            {
                try
                {
                    Vector3 rot = Quaternion.LookRotation(dir, Vector3.up).eulerAngles;
                    FxManager.Instance.SpawnFxSync(RequestId, spawn, rot, player.UID, null);
                }
                catch (Exception e)
                {
                    Plugin.Log.LogWarning("[Fireball] request failed: " + e.Message);
                }

                Hud.Toast("Fireball");
                Plugin.Log.LogInfo("[Fireball] request sent");
                return;
            }

            ExecuteCast(player.UID, spawn, dir);
        }

        /// <summary>Host receives a modded client's request and runs the authoritative cast.</summary>
        public static void HandleRequest(ulong ownerUid, Vector3 position, Vector3 direction)
        {
            if (!NetManager.Instance.IsHost() || !ModConfig.Enabled.Value) return;
            if (ownerUid == 0UL) return;
            if (direction.sqrMagnitude < 0.0001f) return;
            if (!IsFinite(position) || !IsFinite(direction)) return;

            direction.Normalize();

            if (_nextCastByUid.TryGetValue(ownerUid, out float next) && Time.unscaledTime < next) return;
            _nextCastByUid[ownerUid] = Time.unscaledTime + Mathf.Max(0.5f, ModConfig.FireballCooldown.Value);

            var manager = UnitManager.Instance;
            if (manager == null || manager.GetUnitByUID(ownerUid) == null) return;

            ExecuteCast(ownerUid, position, direction);
        }

        private static void ExecuteCast(ulong ownerUid, Vector3 spawn, Vector3 dir)
        {
            SpawnProjectile(spawn, dir, ownerUid, false, true);

            try
            {
                Vector3 rot = Quaternion.LookRotation(dir, Vector3.up).eulerAngles;
                FxManager.Instance.SpawnFxSync(SpawnFxId, spawn, rot, ownerUid, null);
            }
            catch (Exception e)
            {
                Plugin.Log.LogWarning("[Fireball] spawn sync failed: " + e.Message);
            }

            var manager = UnitManager.Instance;
            if (manager != null && ownerUid == manager.localPlayerUID)
                Hud.Toast("Fireball");

            Plugin.Log.LogInfo($"[Fireball] cast  owner={ownerUid}");
        }

        private static Vector3 GetAimDirection(Unit player)
        {
            var cam = Camera.main;
            if (cam != null)
            {
                Ray ray = cam.ScreenPointToRay(new Vector3(Screen.width * 0.5f, Screen.height * 0.5f, 0f));
                Vector3 d = ray.direction;
                if (IsFinite(d) && d.sqrMagnitude > 0.0001f) return d.normalized;
            }

            Vector3 f = player.transform.forward;
            if (!IsFinite(f) || f.sqrMagnitude < 0.0001f) f = Vector3.forward;
            return f.normalized;
        }

        private static bool IsFinite(Vector3 v)
        {
            return !float.IsNaN(v.x) && !float.IsInfinity(v.x) &&
                   !float.IsNaN(v.y) && !float.IsInfinity(v.y) &&
                   !float.IsNaN(v.z) && !float.IsInfinity(v.z);
        }
        public static void SpawnVisual(Vector3 position, Vector3 dirEuler, ulong ownerUid)
        {
            Vector3 dir = Quaternion.Euler(dirEuler) * Vector3.forward;
            if (dir.sqrMagnitude < 0.0001f) dir = Vector3.forward;
            SpawnProjectile(position, dir.normalized, ownerUid, true, true);
        }

        private static void SpawnProjectile(Vector3 position, Vector3 direction, ulong ownerUid, bool visualOnly, bool visible)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = visualOnly ? "PV_Fireball_Remote" : "PV_Fireball";
            go.transform.position = position;
            go.transform.localScale = Vector3.one * 0.55f;

            var col = go.GetComponent<Collider>();
            if (col != null) col.enabled = false;

            var renderer = go.GetComponent<Renderer>();
            if (renderer != null)
            {
                var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard") ?? Shader.Find("Sprites/Default");
                var mat = new Material(shader);
                var red = new Color(1f, 0.08f, 0.02f, 1f);
                if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", red);
                if (mat.HasProperty("_Color")) mat.SetColor("_Color", red);
                if (mat.HasProperty("_EmissionColor"))
                {
                    mat.EnableKeyword("_EMISSION");
                    mat.SetColor("_EmissionColor", red * 2.5f);
                }
                renderer.material = mat;
                renderer.enabled = visible;
            }

            var light = go.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(1f, 0.35f, 0.1f);
            light.range = 4f;
            light.intensity = 2.5f;
            light.enabled = visible;

            var projectile = go.AddComponent<FireballProjectile>();
            projectile.Direction = direction;
            projectile.Speed = Mathf.Max(5f, ModConfig.FireballSpeed.Value);
            projectile.OwnerUid = ownerUid;
            projectile.VisualOnly = visualOnly;
            projectile.MaxDistance = 40f;
        }

        public static void PlayExplosionSound(Vector3 position)
        {
            if (!_explosionTried)
            {
                _explosionTried = true;
                _explosionClip = LoadClip("fireball_explosion.wav");
            }

            if (_explosionClip == null) return;

            try
            {
                AudioSource.PlayClipAtPoint(_explosionClip, position, 0.9f);
            }
            catch (Exception e)
            {
                Plugin.Log.LogWarning("[Fireball] sound failed: " + e.Message);
            }
        }

        private static AudioClip LoadClip(string file)
        {
            try
            {
                string path = Path.Combine(BepInEx.Paths.PluginPath, "PerfectVanish", file);
                if (!File.Exists(path)) return null;

                byte[] bytes = File.ReadAllBytes(path);
                if (bytes.Length < 44) return null;

                int pos = 12;
                int channels = 1, rate = 44100, bits = 16;
                int dataOffset = -1, dataLength = 0;

                while (pos + 8 <= bytes.Length)
                {
                    string id = System.Text.Encoding.ASCII.GetString(bytes, pos, 4);
                    int size = BitConverter.ToInt32(bytes, pos + 4);

                    if (id == "fmt " && pos + 16 <= bytes.Length)
                    {
                        channels = BitConverter.ToInt16(bytes, pos + 10);
                        rate = BitConverter.ToInt32(bytes, pos + 12);
                        bits = BitConverter.ToInt16(bytes, pos + 22);
                    }
                    else if (id == "data")
                    {
                        dataOffset = pos + 8;
                        dataLength = Math.Min(size, bytes.Length - dataOffset);
                        break;
                    }

                    pos += 8 + size + (size & 1);
                }

                if (dataOffset < 0 || bits != 16 || channels < 1) return null;

                int count = dataLength / 2;
                var samples = new float[count];
                for (int i = 0; i < count; i++)
                    samples[i] = BitConverter.ToInt16(bytes, dataOffset + i * 2) / 32768f;

                var clip = AudioClip.Create("PV_FireballExplosion", count / channels, channels, rate, false);
                clip.SetData(samples, 0);
                Plugin.Log.LogInfo($"[Fireball] sound loaded ({clip.length:F2}s)");
                return clip;
            }
            catch (Exception e)
            {
                Plugin.Log.LogWarning("[Fireball] sound load failed: " + e.Message);
                return null;
            }
        }

        public static void SpawnSmoke(Vector3 position)
        {
            try
            {
                var go = new GameObject("PV_FireballSmoke");
                go.transform.position = position;

                var ps = go.AddComponent<ParticleSystem>();
                var main = ps.main;
                main.duration = 0.3f;
                main.loop = false;
                main.startLifetime = 0.35f;
                main.startSpeed = 2.0f;
                main.startSize = 2.0f;
                main.startColor = new Color(1f, 0.72f, 0.08f, 0.9f);
                main.maxParticles = 400;
                main.simulationSpace = ParticleSystemSimulationSpace.World;

                var emission = ps.emission;
                emission.rateOverTime = 160f;

                var shape = ps.shape;
                shape.shapeType = ParticleSystemShapeType.Sphere;
                shape.radius = 0.6f;

                var renderer = go.GetComponent<ParticleSystemRenderer>();
                if (renderer != null)
                {
                    var shader = Shader.Find("Universal Render Pipeline/Particles/Unlit")
                                 ?? Shader.Find("Particles/Standard Unlit")
                                 ?? Shader.Find("Sprites/Default");
                    var mat = new Material(shader);
                    var orange = new Color(1f, 0.7f, 0.06f, 0.9f);
                    if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", orange);
                    if (mat.HasProperty("_Color")) mat.SetColor("_Color", orange);
                    renderer.material = mat;
                }

                ps.Play();
                UnityEngine.Object.Destroy(go, 0.7f);
            }
            catch (Exception e)
            {
                Plugin.Log.LogWarning("[Fireball] smoke failed: " + e.Message);
            }
        }

        public static void Explode(Vector3 position, ulong ownerUid)
        {
            if (!NetManager.Instance.IsHost()) return;

            PlayExplosionSound(position);
            try
            {
                FxManager.Instance.SpawnFxSync(SoundFxId, position, Vector3.zero, ownerUid, null);
            }
            catch (Exception e)
            {
                Plugin.Log.LogWarning("[Fireball] sound sync failed: " + e.Message);
            }

            SpawnSmoke(position);

            try
            {
                FxManager.Instance.SpawnFxSync(BurstFxId, position, Vector3.zero, ownerUid, null);
            }
            catch (Exception e)
            {
                Plugin.Log.LogWarning("[Fireball] burst sync failed: " + e.Message);
            }

            StunTeachers(position);
        }

        private static void SpawnNativeBurst(Vector3 position, ulong ownerUid)
        {
            try
            {
                // 100001 is SmokeComponent.SmokeEffectID: the smoke grenade's own effect.
                FxManager.Instance.SpawnFx(NativeSmokeFxId, position, Vector3.zero, ownerUid, null);
                FxManager.Instance.SpawnFxSync(NativeSmokeFxId, position, Vector3.zero, ownerUid, null);

                int bubbleFx = FindNativeBubbleFxId();
                if (bubbleFx > 0)
                {
                    FxManager.Instance.SpawnFx(bubbleFx, position, Vector3.zero, ownerUid, null);
                    FxManager.Instance.SpawnFxSync(bubbleFx, position, Vector3.zero, ownerUid, null);
                }

                Plugin.Log.LogInfo($"[Fireball] native burst smoke={NativeSmokeFxId} bubble={bubbleFx}");
            }
            catch (Exception e)
            {
                Plugin.Log.LogWarning("[Fireball] native burst failed: " + e.Message);
            }
        }

        private static void SpawnNativeBalloon(Vector3 position, Vector3 direction, ulong ownerUid)
        {
            try
            {
                int balloonUnit = FindBalloonUnitId();
                if (balloonUnit <= 0) return;

                var unit = UnitManager.Instance.CreateUnitAuto(
                    balloonUnit, position, Quaternion.LookRotation(direction, Vector3.up).eulerAngles, null);

                var balloon = unit != null ? unit.GetComponent<BalloonComponent>() : null;
                if (balloon == null) return;

                float speed = Mathf.Max(5f, ModConfig.FireballSpeed.Value);
                var launch = new BalloonLaunch_S2C
                {
                    balloonUID = balloon.owner != null ? balloon.owner.UID : 0UL,
                    position = position,
                    direction = direction,
                    rootScale = Vector3.one,
                    speed = speed,
                    duration = 40f / speed,
                    releaseScale = 1f,
                    animationState = 0,
                    animationTime = 0f,
                    sentAt = 0.0,
                    turnDirections = new[] { direction },
                    turnIntervals = new[] { 0.05f },
                    turnSpeed = 1f,
                    deflateSpeed = 1f
                };

                var begin = typeof(BalloonComponent).GetMethod(
                    "BeginFlight", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                begin?.Invoke(balloon, new object[] { launch });

                if (RoomManager.Instance != null)
                    RoomManager.Instance.BroadcastToAll(launch);

                _activeBalloons[ownerUid] = balloon;
                Plugin.Log.LogInfo($"[Fireball] native balloon {balloonUnit} launched (uid {launch.balloonUID})");
            }
            catch (Exception e)
            {
                Plugin.Log.LogWarning("[Fireball] native balloon launch failed: " + e.Message);
            }
        }

        private static void ScheduleBalloonBurst(BalloonComponent balloon, Vector3 position)
        {
            try
            {
                if (balloon == null || balloon.owner == null) return;

                var roundsProp = typeof(BalloonComponent).GetProperty(
                    "CompletedRounds", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                int rounds = roundsProp != null ? (int)roundsProp.GetValue(balloon) : 0;

                var msg = new BalloonBurst_S2C
                {
                    balloonUID = balloon.owner.UID,
                    position = position,
                    chargeStage = rounds
                };

                var delay = balloon.owner.gameObject.AddComponent<BalloonBurstDelay>();
                delay.Balloon = balloon;
                delay.Message = msg;
                delay.Delay = 0.18f;

                Plugin.Log.LogInfo("[Fireball] native balloon burst scheduled");
            }
            catch (Exception e)
            {
                Plugin.Log.LogWarning("[Fireball] balloon burst schedule failed: " + e.Message);
            }
        }

        private static int FindBalloonUnitId()
        {
            if (_balloonUnitId >= 0) return _balloonUnitId;

            _balloonUnitId = 0;
            try
            {
                var table = cfg.Tables.TbUnit;
                if (table == null) return _balloonUnitId;

                foreach (var unit in table.DataList)
                {
                    if (unit == null) continue;
                    if (unit.SubType == (int)EUnitSubType.Balloon)
                    {
                        _balloonUnitId = unit.Id;
                        Plugin.Log.LogInfo($"[Fireball] balloon unit id {unit.Id}: {unit.ModelPath}");
                        break;
                    }
                }
            }
            catch (Exception e)
            {
                Plugin.Log.LogWarning("[Fireball] balloon unit lookup failed: " + e.Message);
            }

            return _balloonUnitId;
        }

        private static int FindNativeBubbleFxId()
        {
            if (_nativeBubbleFxId >= 0) return _nativeBubbleFxId;

            _nativeBubbleFxId = 0;
            try
            {
                var table = cfg.Tables.TbFx;
                if (table == null) return _nativeBubbleFxId;

                foreach (var fx in table.DataList)
                {
                    if (fx == null || string.IsNullOrEmpty(fx.AssetPath)) continue;

                    string p = fx.AssetPath;
                    if (p.IndexOf("Bubble", StringComparison.OrdinalIgnoreCase) >= 0 ||
                        p.IndexOf("Balloon", StringComparison.OrdinalIgnoreCase) >= 0 ||
                        p.IndexOf("Gum", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        _nativeBubbleFxId = fx.ID;
                        Plugin.Log.LogInfo($"[Fireball] native bubble fx {fx.ID}: {p}");
                        break;
                    }
                }
            }
            catch (Exception e)
            {
                Plugin.Log.LogWarning("[Fireball] bubble fx lookup failed: " + e.Message);
            }

            return _nativeBubbleFxId;
        }

        private static void StunTeachers(Vector3 position)
        {
            try
            {
                var manager = UnitManager.Instance;
                if (manager == null) return;

                float radius = Mathf.Max(1f, ModConfig.FireballRadius.Value);
                float duration = Mathf.Max(0.5f, ModConfig.FireballStunDuration.Value);
                var seen = new HashSet<ulong>();

                void Check(Unit unit)
                {
                    if (unit == null || unit.IsDead) return;
                    if (!seen.Add(unit.UID)) return;
                    if (!unit.IsTeacher) return;
                    if (Vector3.Distance(unit.Position, position) > radius) return;

                    ApplyTeacherStun(unit, duration);

                    try
                    {
                        FxManager.Instance.SpawnFxSync(
                            StunFxId, unit.Position, Vector3.zero, unit.UID, null);
                    }
                    catch (Exception e)
                    {
                        Plugin.Log.LogWarning("[Fireball] stun sync failed: " + e.Message);
                    }
                }

                if (manager.unitsDict != null)
                    foreach (var unit in manager.unitsDict.Values) Check(unit);

                if (manager.playerList != null)
                    foreach (var unit in manager.playerList) Check(unit);
            }
            catch (Exception e)
            {
                Plugin.Log.LogWarning("[Fireball] stun failed: " + e.Message);
            }
        }

        /// <summary>Applies the vanilla teacher stun (visuals + state) and then overrides duration.</summary>
        public static void ApplyTeacherStun(Unit unit, float duration)
        {
            if (unit == null) return;

            try
            {
                var stun = unit.GetComponent<TeacherStunComponent>();
                if (stun == null)
                {
                    Plugin.Log.LogWarning($"[Fireball] teacher {unit.UID} has no TeacherStunComponent");
                    return;
                }

                // GetStun() runs ApplyStun + ApplyStunVisuals (animation/FSM), which is what
                // makes the stun visible. ApplyStun alone only sets the remaining timer.
                stun.GetStun();

                var method = typeof(TeacherStunComponent).GetMethod(
                    "ApplyStun", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                method?.Invoke(stun, new object[] { Mathf.Max(0.5f, duration) });

                Plugin.Log.LogInfo($"[Fireball] teacher {unit.UID} stunned {duration:F1}s");
            }
            catch (Exception e)
            {
                Plugin.Log.LogWarning("[Fireball] teacher stun failed: " + e.Message);
            }
        }
    }
    internal class BalloonBurstDelay : MonoBehaviour
    {
        public BalloonComponent Balloon;
        public BalloonBurst_S2C Message;
        public float Delay = 0.18f;

        private float _elapsed;
        private bool _done;

        private void Update()
        {
            if (_done) return;

            _elapsed += Time.deltaTime;
            if (_elapsed < Delay) return;

            _done = true;
            try
            {
                if (Balloon != null)
                {
                    var commit = typeof(BalloonComponent).GetMethod(
                        "CommitBurst", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                    commit?.Invoke(Balloon, new object[] { Message, null });
                    Plugin.Log.LogInfo("[Fireball] native balloon CommitBurst");
                }
            }
            catch (Exception e)
            {
                Plugin.Log.LogWarning("[Fireball] balloon burst failed: " + e.Message);
            }

            Destroy(this);
        }
    }

    internal class FireballProjectile : MonoBehaviour
    {
        public Vector3 Direction;
        public float Speed;
        public ulong OwnerUid;
        public bool VisualOnly;
        public float MaxDistance;

        private float _travelled;

        private void Update()
        {
            if (Direction.sqrMagnitude < 0.0001f) Direction = Vector3.forward;
            Direction.Normalize();

            float step = Speed * Time.deltaTime;
            if (step <= 0f) return;

            if (!VisualOnly)
            {
                if (Physics.SphereCast(transform.position, 0.28f, Direction, out RaycastHit hit, step + 0.05f,
                        ~0, QueryTriggerInteraction.Ignore))
                {
                    var hitUnit = hit.collider.GetComponentInParent<Unit>();
                    if (hitUnit == null || hitUnit.UID != OwnerUid)
                    {
                        Fireball.Explode(hit.point, OwnerUid);
                        Destroy(gameObject);
                        return;
                    }
                }
            }

            transform.position += Direction * step;
            _travelled += step;

            if (_travelled >= MaxDistance)
                Destroy(gameObject);
        }
    }
}
