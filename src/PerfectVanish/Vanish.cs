using System;
using System.Collections.Generic;
using BepInEx.Logging;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace PerfectVanish
{
    public enum VanishKind
    {
        Normal = 0,
        Perfect = 1
    }

    /// <summary>
    /// The whole "perfect vanish" state machine: invincibility window, perfect window,
    /// cooldown, speed buff and the target (local player or a whitelisted SteamID).
    /// </summary>
    internal static class Vanish
    {
        public static float InvincibleUntil;
        public static float SpeedUntil;
        public static float PerfectUntil;
        public static float CooldownUntil;
        public static VanishKind LastKind = VanishKind.Perfect;

        /// <summary>Remaining perfect vanishes this round; 0 when unlimited.</summary>
        public static int PerfectUsesLeft;

        private static float _lastNormalAnnounce = -999f;
        private static float _lastPerfectAnnounce = -999f;
        private static string _roundScene;
        private static ulong _roundLocalUid;

        private static readonly List<ulong> Whitelist = new List<ulong>();
        private static readonly Dictionary<ulong, float> _remoteProtectedUntil = new Dictionary<ulong, float>();
        private static readonly Dictionary<ulong, float> _relayAt = new Dictionary<ulong, float>();
        private static string _whitelistRaw;

        public static bool Invincible => Time.unscaledTime < InvincibleUntil;
        public static bool InPerfectWindow => Time.unscaledTime < PerfectUntil;
        public static float CooldownLeft => Mathf.Max(0f, CooldownUntil - Time.unscaledTime);
        public static bool OnCooldown => CooldownLeft > 0.01f;
        public static float Remaining => Mathf.Max(0f, InvincibleUntil - Time.unscaledTime);

        public static bool UsesLimited => ModConfig.PerfectUsesPerRound.Value > 0;

        public static float SpeedFactor
        {
            get
            {
                if (!ModConfig.Enabled.Value) return 1f;
                if (Time.unscaledTime >= SpeedUntil) return 1f;
                return LastKind == VanishKind.Perfect
                    ? ModConfig.PerfectSpeedMultiplier.Value
                    : ModConfig.NormalSpeedMultiplier.Value;
            }
        }

        public static void ResetRound()
        {
            PerfectUsesLeft = UsesLimited ? ModConfig.PerfectUsesPerRound.Value : 0;
            _remoteProtectedUntil.Clear();
        }

        /// <summary>Called every frame: a new scene or a new local unit starts a new round.</summary>
        public static void TickRound()
        {
            string scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
            ulong uid = 0;
            try
            {
                if (UnitManager.Instance != null) uid = UnitManager.Instance.localPlayerUID;
            }
            catch { }

            if (scene != _roundScene || uid != _roundLocalUid)
            {
                _roundScene = scene;
                _roundLocalUid = uid;
                ResetRound();
                Plugin.Log.LogInfo($"[Vanish] new round: scene={scene} perfectUses={PerfectUsesLeft}");
            }
        }

        private static bool TryConsumePerfectUse()
        {
            if (!UsesLimited) return true;
            if (PerfectUsesLeft <= 0) return false;
            PerfectUsesLeft--;
            return true;
        }

        /// <summary>
        /// True while the unit is already under a control state (stunned, grabbed, bound or
        /// mounted). Vanishing from inside such a state breaks the teacher's state machine and
        /// can leave the unit stuck, so both the key and automatic triggers are ignored.
        /// </summary>
        public static bool IsControlled(Unit unit)
        {
            if (unit == null) return true;

            try
            {
                if (unit.IsStun) return true;

                var stun = unit.GetComponent<StudentStunComponent>();
                if (stun != null && (stun.isStuned || stun.isRecovery)) return true;

                var caught = unit.GetComponent<BeCatchedComponent>();
                if (caught != null && (caught.catcher != null || caught.CapturingTeacherUID != 0UL)) return true;
            }
            catch { }

            return false;
        }

        public static bool IsLocalTarget(Unit unit)
        {
            return unit != null && ModConfig.Enabled.Value && unit.isLocalPlayer;
        }

        public static bool IsTarget(Unit unit)
        {
            if (unit == null) return false;
            if (!ModConfig.Enabled.Value) return false;

            var scope = ModConfig.Scope.Value;
            if (scope == ScopeMode.LocalPlayer)
                return unit.isLocalPlayer;
            if (scope == ScopeMode.AnyStudent)
                return unit.IsStudent && unit.isPlayer;

            RefreshWhitelist();
            if (Whitelist.Count == 0) return false;

            try
            {
                var role = unit.GetData<RoleData>();
                if (role == null) return false;
                ulong id = role.NetData.SteamID;
                return id != 0UL && Whitelist.Contains(id);
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// Host-only protection for another player's student. The host suppresses the control
        /// and broadcasts the eye/line, so the student is immune even without the mod installed.
        /// Speed and screen visuals cannot be applied to a remote client, only the control block.
        /// </summary>
        private static bool TryProtectRemote(Unit unit, Vector3? sourcePosition)
        {
            if (!NetManager.Instance.IsHost()) return false;

            float now = Time.unscaledTime;
            ulong uid = unit.UID;

            if (_remoteProtectedUntil.TryGetValue(uid, out float until) && now < until)
                return true;

            _remoteProtectedUntil[uid] = now + Mathf.Max(0.5f, ModConfig.PerfectDuration.Value);
            BroadcastEye(unit, sourcePosition);
            Announce(unit, true, false);
            Plugin.Log.LogInfo($"[Vanish] remote vanish for uid {uid}");
            return true;
        }

        private static void RefreshWhitelist()        {
            string raw = ModConfig.SteamIds.Value ?? string.Empty;
            if (raw == _whitelistRaw) return;
            _whitelistRaw = raw;
            Whitelist.Clear();
            foreach (var part in raw.Split(new[] { ',', ';', ' ' }, StringSplitOptions.RemoveEmptyEntries))
            {
                if (ulong.TryParse(part.Trim(), out ulong id) && id != 0)
                    Whitelist.Add(id);
            }
        }

        /// <summary>Called when a control effect is about to land on <paramref name="unit"/>. True = swallow it.</summary>
        public static bool TryNegateHit(Unit unit, Vector3? sourcePosition = null)
        {
            if (!IsTarget(unit)) return false;

            if (IsControlled(unit))
            {
                Plugin.Log.LogInfo("[Vanish] already controlled, vanish skipped");
                return false;
            }

            if (!unit.isLocalPlayer)
            {
                if (!NetManager.Instance.IsHost()) return false;
                return TryProtectRemote(unit, sourcePosition);
            }

            if (Invincible)
            {
                // Already phasing: hit is ignored. A hit inside the perfect window upgrades the phase.
                if (InPerfectWindow)
                    UpgradeToPerfect(unit, sourcePosition);
                return true;
            }

            if (ModConfig.Mode.Value != VanishMode.Auto) return false;
            if (OnCooldown) return false;

            Activate(VanishKind.Perfect, unit, false, sourcePosition);
            return true;
        }

        public static void PressKey()
        {
            if (!ModConfig.Enabled.Value) return;
            var mode = ModConfig.Mode.Value;
            if (mode == VanishMode.Auto) return;

            var local = LocalUnit();
            if (IsControlled(local))
            {
                Plugin.Log.LogInfo("[Vanish] key ignored: already controlled");
                return;
            }

            if (OnCooldown)
            {
                Plugin.Log.LogInfo($"[Vanish] key ignored, cooldown {CooldownLeft:F1}s");
                return;
            }

            LastKind = VanishKind.Normal;
            float now = Time.unscaledTime;

            InvincibleUntil = now + Mathf.Max(0.1f, ModConfig.NormalDuration.Value);
            SpeedUntil = InvincibleUntil;
            PerfectUntil = now + Mathf.Max(0.05f, ModConfig.PerfectWindow.Value);

            if (mode == VanishMode.KeyCooldown)
                CooldownUntil = now + Mathf.Max(0f, ModConfig.Cooldown.Value);

            if (local != null)
            {
                Vector3 facing = EyeFacing(local, null);
                EyeEffect.PlayNormal(local, facing, true);
                EyeEffect.PlayNormalSoundAt(local.transform.position + Vector3.up * 1.2f);
                BroadcastNormalEye(local, facing);
            }

            Announce(local, false, false);
            Plugin.Log.LogInfo("[Vanish] normal phase");
        }

        public static void Activate(VanishKind kind, Unit cueUnit = null, bool forceBroadcast = false,
            Vector3? sourcePosition = null, bool consumeUse = true)
        {
            float now = Time.unscaledTime;

            if (kind == VanishKind.Perfect && consumeUse && !TryConsumePerfectUse())
            {
                Plugin.Log.LogInfo("[Vanish] no perfect uses left, falling back to normal");
                kind = VanishKind.Normal;
            }

            float duration = kind == VanishKind.Perfect
                ? ModConfig.PerfectDuration.Value
                : ModConfig.NormalDuration.Value;

            LastKind = kind;
            InvincibleUntil = Mathf.Max(InvincibleUntil, now + Mathf.Max(0.1f, duration));
            SpeedUntil = InvincibleUntil;
            PerfectUntil = 0f;

            if (ModConfig.Mode.Value == VanishMode.KeyCooldown ||
                (ModConfig.Mode.Value == VanishMode.Auto && ModConfig.AutoCooldownEnabled.Value))
            {
                CooldownUntil = now + Mathf.Max(0f, ModConfig.Cooldown.Value);
            }

            var target = cueUnit ?? LocalUnit();
            Announce(target, kind == VanishKind.Perfect, forceBroadcast);

            if (kind == VanishKind.Perfect)
            {
                BroadcastEye(target, sourcePosition);
                Driver.PlayVisuals(target, ModConfig.PerfectDuration.Value);
            }
            Plugin.Log.LogInfo($"[Vanish] {kind} phase, {duration:F2}s, uses left {PerfectUsesLeft}");
        }

        private static void UpgradeToPerfect(Unit unit, Vector3? sourcePosition = null)
        {
            if (!TryConsumePerfectUse())
            {
                Plugin.Log.LogInfo("[Vanish] perfect window hit, but no uses left");
                return;
            }

            float now = Time.unscaledTime;
            float duration = ModConfig.PerfectDuration.Value;
            LastKind = VanishKind.Perfect;
            InvincibleUntil = Mathf.Max(InvincibleUntil, now + Mathf.Max(0.1f, duration));
            SpeedUntil = InvincibleUntil;
            PerfectUntil = 0f;
            Announce(unit, true);
            BroadcastEye(unit, sourcePosition);
            Driver.PlayVisuals(unit, duration);
            Plugin.Log.LogInfo($"[Vanish] upgraded to PERFECT phase, uses left {PerfectUsesLeft}");
        }

        private static Unit LocalUnit()
        {
            try
            {
                var manager = UnitManager.Instance;
                return manager?.GetUnitByUID(manager.localPlayerUID);
            }
            catch
            {
                return null;
            }
        }

        private static int RoomPlayerCount()
        {
            try
            {
                var room = RoomManager.Instance?.CurrentRoom;
                return room == null ? -1 : room.PlayerCount;
            }
            catch
            {
                return -1;
            }
        }

        /// <summary>Debug: render the eye on yourself so position/size can be tuned without a second player.</summary>
        public static void PreviewEyeLocal()
        {
            EyeEffect.PlayLocal(LocalUnit());
        }

        /// <summary>Debug helper: prove the broadcast path works without waiting for a chalk hit.</summary>
        public static void TestBroadcast()
        {
            var unit = LocalUnit();
            if (unit == null)
            {
                Plugin.Log.LogWarning("[Vanish] test broadcast: no local unit, are you in a room?");
                return;
            }

            Plugin.Log.LogInfo($"[Vanish] test broadcast: host={NetManager.Instance.IsHost()} players={RoomPlayerCount()}");
            Announce(unit, true, true);
        }

        /// <summary>
        /// Host only: push a short notification to every client through the game's own
        /// ElevatorTip message, so even unmodded players get the "wait, what?" moment.
        /// Normal and perfect have separate lines and separate throttles.
        /// </summary>
        private static void Announce(Unit unit, bool perfect, bool force = false)
        {
            bool enabled = perfect ? ModConfig.AnnouncePerfect.Value : ModConfig.AnnounceNormal.Value;
            if (!enabled) return;

            string format = perfect ? ModConfig.AnnounceFormatPerfect.Value : ModConfig.AnnounceFormatNormal.Value;
            if (string.IsNullOrEmpty(format)) return;

            if (unit == null)
            {
                Plugin.Log.LogInfo("[Vanish] announce skipped: no unit (press F8 inside a room)");
                return;
            }

            try
            {
                if (!NetManager.Instance.IsHost())
                {
                    Plugin.Log.LogInfo("[Vanish] announce skipped (not host)");
                    return;
                }

                float now = Time.unscaledTime;
                float cooldown = force ? 0f : Mathf.Max(0f, ModConfig.CueCooldown.Value);
                float last = perfect ? _lastPerfectAnnounce : _lastNormalAnnounce;
                if (now - last < cooldown)
                {
                    Plugin.Log.LogInfo("[Vanish] announce throttled");
                    return;
                }

                if (perfect) _lastPerfectAnnounce = now;
                else _lastNormalAnnounce = now;

                string name = null;
                var role = unit.GetData<RoleData>();
                if (role != null) name = role.NetData.Name;
                if (string.IsNullOrEmpty(name)) name = "???";

                string text = string.Format(format, name);
                RoomManager.Instance.BroadcastToAll(new ElevatorTip_S2C { text = text });
                Plugin.Log.LogInfo("[Vanish] announcement sent: " + text);
            }
            catch (Exception e)
            {
                Plugin.Log.LogWarning("[Vanish] announce failed: " + e.Message);
            }
        }

        /// <summary>
        /// Host only: send the eye through the game's FX channel. The response is broadcast to
        /// every client and each modded one spawns the billboard on this unit; the game already
        /// skips the creator, so the host never sees it on themselves.
        /// </summary>
        private static void BroadcastEye(Unit unit, Vector3? sourcePosition = null)
        {
            if (!ModConfig.ShowEye.Value || unit == null) return;

            try
            {
                Vector3 facing = EyeFacing(unit, sourcePosition);
                Vector3 rot = Quaternion.LookRotation(facing, Vector3.up).eulerAngles;

                bool alt = UnityEngine.Random.value < 0.5f;
                int id = alt ? EyeEffect.PerfectIdB : EyeEffect.PerfectIdA;

                FxManager.Instance.SpawnFxSync(id, unit.Position, rot, unit.UID, null);
                EyeEffect.StopNormal(unit.UID);
                EyeEffect.PlayPerfectSoundAt(unit.transform.position + Vector3.up * 1.2f, alt);
                Plugin.Log.LogInfo($"[Vanish] perfect eye sync sent (uid {unit.UID}, altSound={alt})");
            }
            catch (Exception e)
            {
                Plugin.Log.LogWarning("[Vanish] eye sync failed: " + e.Message);
            }
        }

        private static void BroadcastNormalEye(Unit unit, Vector3 facing)
        {
            if (!ModConfig.ShowEye.Value || unit == null) return;

            try
            {
                Vector3 rot = Quaternion.LookRotation(facing, Vector3.up).eulerAngles;
                FxManager.Instance.SpawnFxSync(EyeEffect.NormalId, unit.Position, rot, unit.UID, null);
                Plugin.Log.LogInfo($"[Vanish] normal eye sync sent (uid {unit.UID})");
            }
            catch (Exception e)
            {
                Plugin.Log.LogWarning("[Vanish] normal eye sync failed: " + e.Message);
            }
        }

        /// <summary>
        /// Host side relay: a modded client's eye sync arrives at the server, and the host
        /// broadcasts the notification so unmodded clients see the trigger too.
        /// </summary>
        public static void RelayAnnounce(ulong creatorUid)
        {
            if (!ModConfig.AnnouncePerfect.Value) return;
            string format = ModConfig.AnnounceFormatPerfect.Value;
            if (string.IsNullOrEmpty(format)) return;

            try
            {
                var manager = UnitManager.Instance;
                if (manager == null) return;
                if (creatorUid == manager.localPlayerUID) return; // host announces its own triggers

                float now = Time.unscaledTime;
                if (_relayAt.TryGetValue(creatorUid, out float last) && now - last < Mathf.Max(0f, ModConfig.CueCooldown.Value))
                    return;
                _relayAt[creatorUid] = now;

                var unit = manager.GetUnitByUID(creatorUid);
                string name = null;
                if (unit != null)
                {
                    var role = unit.GetData<RoleData>();
                    if (role != null) name = role.NetData.Name;
                }
                if (string.IsNullOrEmpty(name)) name = "???";

                string text = string.Format(format, name);
                RoomManager.Instance.BroadcastToAll(new ElevatorTip_S2C { text = text });
                Plugin.Log.LogInfo("[Vanish] relayed announcement: " + text);
            }
            catch (Exception e)
            {
                Plugin.Log.LogWarning("[Vanish] relay announce failed: " + e.Message);
            }
        }

        /// <summary>
        /// Direction the eye should face: towards the damage source when known, otherwise the
        /// character's own facing. The eye itself is placed on the opposite side (the back).
        /// </summary>
        private static Vector3 EyeFacing(Unit unit, Vector3? sourcePosition)
        {
            if (sourcePosition.HasValue)
            {
                Vector3 toSource = sourcePosition.Value - unit.transform.position;
                toSource.y = 0f;
                if (toSource.sqrMagnitude > 0.0004f) return toSource.normalized;
            }

            Vector3 forward = unit.transform.forward;
            forward.y = 0f;
            if (forward.sqrMagnitude > 0.0004f) return forward.normalized;

            return Vector3.forward;
        }

        public static void Clear()
        {
            Driver.StopVisuals();
            EyeEffect.ClearAll();
            InvincibleUntil = 0f;
            SpeedUntil = 0f;
            PerfectUntil = 0f;
            CooldownUntil = 0f;
        }
    }
}
