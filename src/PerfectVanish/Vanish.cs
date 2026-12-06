using System;
using System.Collections.Generic;
using System.Text;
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
        public const int ConfigIdA = 990010;
        public const int ConfigIdB = 990011;
        public const int ConfigIdC = 990012;
        public const int ConfigRequestId = 990013;
        public const int FormatFxId = 990025;

        private static readonly Dictionary<ulong, float> _remoteProtectedUntil = new Dictionary<ulong, float>();
        private static readonly Dictionary<ulong, string> _clientFormats = new Dictionary<ulong, string>();
        private static readonly Dictionary<ulong, byte[]> _formatBuffers = new Dictionary<ulong, byte[]>();
        private static readonly Dictionary<ulong, HashSet<int>> _formatReceived = new Dictionary<ulong, HashSet<int>>();
        private static float _hostConfigUntil = -1f;
        private static float _nextConfigSend;
        private static float _nextConfigRequest;
        private static float _nextFormatSend;

        /// <summary>
        /// A client may only hide its local stun when the host is known to have the mod and
        /// therefore also suppressed the server-side broadcast. Otherwise we would show a
        /// standing/moving player while everyone else sees a knocked-down one.
        /// </summary>
        public static bool CanHideLocalStun
        {
            get
            {
                if (NetManager.Instance.IsHost()) return true;
                return Time.unscaledTime < _hostConfigUntil;
            }
        }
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
                return unit.isPlayer && (unit.IsStudent || unit.IsTeacher);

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
        /// Host side: a modded client's vanish is only visual on that client, so the host must
        /// also swallow the control. The client's normal/perfect FX request doubles as the
        /// "I am phasing" claim; the host keeps the UID protected for that duration.
        /// </summary>
        public static void MarkRemoteProtected(ulong uid, float duration)
        {
            if (uid == 0UL || !ModConfig.Enabled.Value) return;

            float until = Time.unscaledTime + Mathf.Max(0.2f, duration);
            if (_remoteProtectedUntil.TryGetValue(uid, out float old) && old >= until) return;
            _remoteProtectedUntil[uid] = until;
            Plugin.Log.LogInfo($"[Vanish] remote protection marked uid={uid} for {duration:F2}s");

            // A teacher may have grabbed in the same frame, before this packet arrived.
            // Release that grab so the vanish still wins the race.
            var manager = UnitManager.Instance;
            var unit = manager != null ? manager.GetUnitByUID(uid) : null;
            if (unit != null) ReleaseIfCaught(unit);
        }

        private static void ReleaseIfCaught(Unit unit)
        {
            try
            {
                var be = unit.GetComponent<BeCatchedComponent>();
                if (be == null || be.catcher == null) return;

                var catcher = be.catcher.GetComponent<CatchComponent>();
                if (catcher == null) return;

                catcher.ReleaseUnit(false, true);
                Plugin.Log.LogInfo($"[Vanish] released quick grab on uid={unit.UID}");
            }
            catch (Exception e)
            {
                Plugin.Log.LogWarning("[Vanish] release quick grab failed: " + e.Message);
            }
        }

        private static bool IsRemoteProtected(ulong uid)
        {
            return _remoteProtectedUntil.TryGetValue(uid, out float until) && Time.unscaledTime < until;
        }

        /// <summary>Host pushes its gameplay numbers so member panels cannot desync the room.</summary>
        public static void TickHostConfig()
        {
            if (NetManager.Instance.IsHost())
            {
                if (Time.unscaledTime < _nextConfigSend) return;
                _nextConfigSend = Time.unscaledTime + 10f;
                SendHostConfig();
                return;
            }

            // Client: keep asking until the host answers, then stop until the values expire.
            if (Time.unscaledTime < _hostConfigUntil) return;
            if (Time.unscaledTime < _nextConfigRequest) return;
            _nextConfigRequest = Time.unscaledTime + 5f;

            try
            {
                var manager = UnitManager.Instance;
                if (manager == null) return;
                FxManager.Instance.SpawnFxSync(ConfigRequestId, Vector3.zero, Vector3.zero, manager.localPlayerUID, null);
            }
            catch (Exception e)
            {
                Plugin.Log.LogWarning("[Vanish] config request failed: " + e.Message);
            }
        }

        public static void SendHostConfig()
        {
            if (!ModConfig.Enabled.Value || !NetManager.Instance.IsHost()) return;

            try
            {
                var manager = UnitManager.Instance;
                if (manager == null) return;
                ulong hostUid = manager.localPlayerUID;

                FxManager.Instance.SpawnFxSync(ConfigIdA, Vector3.zero, new Vector3(
                    ModConfig.Cooldown.Value,
                    ModConfig.NormalDuration.Value,
                    ModConfig.NormalSpeedMultiplier.Value), hostUid, null);

                FxManager.Instance.SpawnFxSync(ConfigIdB, Vector3.zero, new Vector3(
                    ModConfig.PerfectDuration.Value,
                    ModConfig.PerfectSpeedMultiplier.Value,
                    ModConfig.PerfectWindow.Value), hostUid, null);

                FxManager.Instance.SpawnFxSync(ConfigIdC, Vector3.zero, new Vector3(
                    ModConfig.PerfectUsesPerRound.Value,
                    ModConfig.SlowScale.Value,
                    ModConfig.SlowDuration.Value), hostUid, null);
            }
            catch (Exception e)
            {
                Plugin.Log.LogWarning("[Vanish] config send failed: " + e.Message);
            }
        }

        public static void ReceiveHostConfig(int id, Vector3 value)
        {
            if (NetManager.Instance.IsHost()) return;

            _hostConfigUntil = Time.unscaledTime + 15f;

            if (id == ConfigIdA)
            {
                ModConfig.Cooldown.Value = value.x;
                ModConfig.NormalDuration.Value = value.y;
                ModConfig.NormalSpeedMultiplier.Value = value.z;
            }
            else if (id == ConfigIdB)
            {
                ModConfig.PerfectDuration.Value = value.x;
                ModConfig.PerfectSpeedMultiplier.Value = value.y;
                ModConfig.PerfectWindow.Value = value.z;
            }
            else if (id == ConfigIdC)
            {
                ModConfig.PerfectUsesPerRound.Value = Mathf.Max(0, Mathf.RoundToInt(value.x));
                ModConfig.SlowScale.Value = Mathf.Clamp(value.y, 0.05f, 1f);
                ModConfig.SlowDuration.Value = Mathf.Max(0f, value.z);
            }

            Plugin.Log.LogInfo($"[Vanish] host config applied (id {id})");
        }

        private static void RefreshWhitelist()
        {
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
            if (unit == null) return false;

            if (!unit.isLocalPlayer)
            {
                // Every client that received the vanish claim must also refuse to grab it,
                // otherwise a client-side teacher can beat the host's suppression.
                if (IsRemoteProtected(unit.UID))
                {
                    Plugin.Log.LogInfo("[Vanish] remote protected, control swallowed");
                    return true;
                }
                return false;
            }

            if (!IsTarget(unit)) return false;

            if (IsControlled(unit))
            {
                Plugin.Log.LogInfo("[Vanish] already controlled, vanish skipped");
                return false;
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
                if (ModConfig.ShowEye.Value)
                {
                    EyeEffect.PlayNormal(local, facing, true);
                    EyeEffect.PlayNormalSoundAt(local.transform.position + Vector3.up * 1.2f);
                }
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
        /// Normal: local-only line. Perfect: every modded client formats the trigger with its
        /// own design and shows it locally (see AnnounceSpectator); no host relay.
        /// F10 (force) is the only path that still broadcasts, for connectivity testing.
        /// </summary>
        private static void Announce(Unit unit, bool perfect, bool force = false)
        {
            if (perfect)
            {
                BroadcastPerfectTip(unit != null ? unit.UID : 0UL, force);
                return;
            }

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

                string text = FormatAnnounce(unit, format);
                if (force)
                {
                    RoomManager.Instance.BroadcastToAll(new ElevatorTip_S2C { text = text });
                    Plugin.Log.LogInfo("[Vanish] test broadcast: " + text);
                }
                else if (perfect)
                {
                    // Perfect tips are broadcast by the host with the trigger's own line.
                }
                else
                {
                    Hud.Toast(text);
                    Plugin.Log.LogInfo("[Vanish] local announce: " + text);
                }
            }
            catch (Exception e)
            {
                Plugin.Log.LogWarning("[Vanish] announce failed: " + e.Message);
            }
        }

        /// <summary>Perfect FX received: each client prints its own configured line locally.</summary>
        public static void AnnounceSpectator(Unit unit)
        {
            if (!ModConfig.AnnouncePerfect.Value) return;
            string format = ModConfig.AnnounceFormatPerfect.Value;
            if (string.IsNullOrEmpty(format) || unit == null) return;

            try
            {
                float now = Time.unscaledTime;
                if (now - _lastPerfectAnnounce < Mathf.Max(0f, ModConfig.CueCooldown.Value)) return;
                _lastPerfectAnnounce = now;

                ShowNativeTip(FormatAnnounce(unit, format));
            }
            catch (Exception e)
            {
                Plugin.Log.LogWarning("[Vanish] spectator announce failed: " + e.Message);
            }
        }

        private static void ShowNativeTip(string text)
        {
            try
            {
                var method = typeof(ElevatorComponent).GetMethod(
                    "DisplayButtonTip", System.Reflection.BindingFlags.Static |
                                       System.Reflection.BindingFlags.Public |
                                       System.Reflection.BindingFlags.NonPublic);

                if (method != null) method.Invoke(null, new object[] { text });
                else Hud.ToastTop(text);
            }
            catch
            {
                Hud.ToastTop(text);
            }
        }
        private static string FormatAnnounce(Unit unit, string format)
        {
            string name = null;
            var role = unit.GetData<RoleData>();
            if (role != null) name = role.NetData.Name;
            if (string.IsNullOrEmpty(name)) name = "???";
            return string.Format(format, name);
        }

        /// <summary>
        /// Host only: send the eye through the game's FX channel. The response is broadcast to
        /// every client and each modded one spawns the billboard on this unit; the game already
        /// skips the creator, so the host never sees it on themselves.
        /// </summary>
        /// <summary>Clients periodically push their own perfect line to the host.</summary>
        public static void TickFormatSync()
        {
            if (NetManager.Instance.IsHost()) return;
            if (Time.unscaledTime < _nextFormatSend) return;
            _nextFormatSend = Time.unscaledTime + 15f;
            SendFormatNow();
        }

        /// <summary>Send the local perfect format to the host as 6-byte FX packets.</summary>
        public static void SendFormatNow()
        {
            if (NetManager.Instance.IsHost()) return;

            try
            {
                var manager = UnitManager.Instance;
                if (manager == null) return;

                string text = ModConfig.AnnounceFormatPerfect.Value ?? string.Empty;
                byte[] bytes = Encoding.UTF8.GetBytes(text);
                if (bytes.Length > 180) Array.Resize(ref bytes, 180);

                int total = Math.Max(1, (bytes.Length + 3) / 4);
                ulong uid = manager.localPlayerUID;

                for (int i = 0; i < total; i++)
                {
                    int b0 = i * 4 < bytes.Length ? bytes[i * 4] : 0;
                    int b1 = i * 4 + 1 < bytes.Length ? bytes[i * 4 + 1] : 0;
                    int b2 = i * 4 + 2 < bytes.Length ? bytes[i * 4 + 2] : 0;
                    int b3 = i * 4 + 3 < bytes.Length ? bytes[i * 4 + 3] : 0;
                    int b4 = i * 6 + 4 < bytes.Length ? bytes[i * 6 + 4] : 0;
                    int b5 = i * 6 + 5 < bytes.Length ? bytes[i * 6 + 5] : 0;

                    FxManager.Instance.SpawnFxSync(FormatFxId,
                        new Vector3(i, total, b0),
                        new Vector3(b1, b2, b3),
                        uid, null);
                }
            }
            catch (Exception e)
            {
                Plugin.Log.LogWarning("[Vanish] format sync failed: " + e.Message);
            }
        }

        /// <summary>Host side: rebuild a client's perfect format from the byte packets.</summary>
        public static void HandleFormatPacket(ulong uid, Vector3 pos, Vector3 rot)
        {
            if (!NetManager.Instance.IsHost() || uid == 0UL) return;

            int index = Mathf.RoundToInt(pos.x);
            int total = Mathf.RoundToInt(pos.y);
            if (total < 1 || total > 64 || index < 0 || index >= total) return;

            if (!_formatBuffers.TryGetValue(uid, out byte[] buffer) || buffer.Length != total * 4)
            {
                buffer = new byte[total * 4];
                _formatBuffers[uid] = buffer;
                _formatReceived[uid] = new HashSet<int>();
            }

            buffer[index * 4] = (byte)Mathf.Clamp(Mathf.RoundToInt(pos.z), 0, 255);
            buffer[index * 4 + 1] = (byte)Mathf.Clamp(Mathf.RoundToInt(rot.x), 0, 255);
            buffer[index * 4 + 2] = (byte)Mathf.Clamp(Mathf.RoundToInt(rot.y), 0, 255);
            buffer[index * 4 + 3] = (byte)Mathf.Clamp(Mathf.RoundToInt(rot.z), 0, 255);
            buffer[index * 6 + 4] = 0;
            buffer[index * 6 + 5] = 0;

            var received = _formatReceived[uid];
            received.Add(index);

            if (received.Count < total) return;

            string text = Encoding.UTF8.GetString(buffer).TrimEnd('\0');
            _clientFormats[uid] = text;
            _formatBuffers.Remove(uid);
            _formatReceived.Remove(uid);
            Plugin.Log.LogInfo($"[Vanish] client format uid={uid}: {text}");
        }

        /// <summary>Host broadcasts the trigger's own perfect line to every client.</summary>
        public static void BroadcastPerfectTip(ulong uid, bool force = false)
        {
            if (!NetManager.Instance.IsHost()) return;
            if (!ModConfig.AnnouncePerfect.Value) return;

            string format = null;
            var manager = UnitManager.Instance;
            if (manager != null && uid == manager.localPlayerUID)
                format = ModConfig.AnnounceFormatPerfect.Value;
            else
                _clientFormats.TryGetValue(uid, out format);

            if (string.IsNullOrEmpty(format))
                format = ModConfig.AnnounceFormatPerfect.Value;
            if (string.IsNullOrEmpty(format)) return;

            float now = Time.unscaledTime;
            if (!force && now - _lastPerfectAnnounce < Mathf.Max(0f, ModConfig.CueCooldown.Value))
                return;
            _lastPerfectAnnounce = now;

            string name = GetUnitName(uid);
            string text = string.Format(format, name);

            try
            {
                if (RoomManager.Instance != null)
                    RoomManager.Instance.BroadcastToAll(new ElevatorTip_S2C { text = text });

                Plugin.Log.LogInfo($"[Vanish] perfect tip uid={uid}: {text}");
            }
            catch (Exception e)
            {
                Plugin.Log.LogWarning("[Vanish] perfect tip failed: " + e.Message);
            }
        }

        private static string GetUnitName(ulong uid)
        {
            try
            {
                var manager = UnitManager.Instance;
                var unit = manager != null ? manager.GetUnitByUID(uid) : null;
                if (unit != null)
                {
                    var role = unit.GetData<RoleData>();
                    if (role != null && !string.IsNullOrEmpty(role.NetData.Name))
                        return role.NetData.Name;
                }
            }
            catch
            {
            }
            return "???";
        }

        private static void BroadcastEye(Unit unit, Vector3? sourcePosition = null)
        {
            // Always send: the host uses this packet as the "client is phasing" claim even when
            // the local player turned the eye sprite off.
            if (unit == null) return;

            if (!NetManager.Instance.IsHost())
                SendFormatNow();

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
            if (unit == null) return;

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
