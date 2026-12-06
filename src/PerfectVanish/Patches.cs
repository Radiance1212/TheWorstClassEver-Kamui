using System;
using HarmonyLib;
using UnityEngine;

namespace PerfectVanish
{
    /// <summary>
    /// Any stun (chalk, banana, sword, skill) about to be applied on the host. Swallowing the
    /// prefix also skips the BroadcastToAllExceptHost inside GetStun, so the stun never leaves
    /// this machine.
    /// </summary>
    [HarmonyPatch(typeof(StudentStunComponent), nameof(StudentStunComponent.GetStun))]
    internal static class StunGetPatch
    {
        private static bool Prefix(StudentStunComponent __instance, EStunType stunType)
        {
            try
            {
                if (Vanish.TryNegateHit(__instance.owner))
                {
                    Plugin.Log.LogInfo($"[Vanish] {stunType} stun swallowed (host path)");
                    return false;
                }
            }
            catch (Exception e)
            {
                Plugin.Log.LogError(e);
            }
            return true;
        }
    }

    /// <summary>Replicated stun arriving on a client. Only the local screen can be protected here.</summary>
    [HarmonyPatch(typeof(StudentStunComponent), nameof(StudentStunComponent.OnResponseStunState))]
    internal static class StunResponsePatch
    {
        private static bool Prefix(StudentStunComponent __instance, bool isStun, EStunType stunType)
        {
            if (!isStun) return true;
            try
            {
                if (Vanish.TryNegateHit(__instance.owner))
                {
                    Plugin.Log.LogInfo($"[Vanish] {stunType} stun response swallowed");
                    return false;
                }
            }
            catch (Exception e)
            {
                Plugin.Log.LogError(e);
            }
            return true;
        }
    }

    /// <summary>Last line of defence: skills that call ApplyStun directly, without GetStun.</summary>
    [HarmonyPatch(typeof(StudentStunComponent), "ApplyStun")]
    internal static class StunApplyPatch
    {
        private static bool Prefix(StudentStunComponent __instance)
        {
            try
            {
                if (Vanish.TryNegateHit(__instance.owner))
                {
                    Plugin.Log.LogInfo("[Vanish] direct ApplyStun swallowed");
                    return false;
                }
            }
            catch (Exception e)
            {
                Plugin.Log.LogError(e);
            }
            return true;
        }
    }

    /// <summary>
    /// Host side of the chalk hit: resolves the teacher so the eye can face the thrower and
    /// swallows the request before the distance check / stun broadcast.
    /// </summary>
    [HarmonyPatch(typeof(UnitMessageHandler), nameof(UnitMessageHandler.OnChalkHitRequest))]
    internal static class ChalkHitPatch
    {
        private static bool Prefix(object[] __args)
        {
            try
            {
                if (__args == null || __args.Length < 2) return true;
                var request = (ChalkHitRequest_C2S)__args[1];

                var manager = UnitManager.Instance;
                if (manager == null) return true;

                var target = manager.GetUnitByUID(request.UnitUID);
                if (target == null) return true;

                var teacher = manager.GetUnitByUID(request.TeacherUID);
                Vector3? source = teacher != null ? (Vector3?)teacher.Position : null;

                if (Vanish.TryNegateHit(target, source))
                {
                    Plugin.Log.LogInfo("[Vanish] chalk request swallowed (host)");
                    return false;
                }
            }
            catch (Exception e)
            {
                Plugin.Log.LogError(e);
            }
            return true;
        }
    }

    /// <summary>Female teacher's bind skill: the student gets mounted on the punish pillar.</summary>
    [HarmonyPatch(typeof(SkillMessageHandler), nameof(SkillMessageHandler.OnTeacherBindStudentMessageResponse))]
    internal static class BindStudentPatch
    {
        private static bool Prefix(object[] __args)
        {
            try
            {
                if (__args == null || __args.Length < 1) return true;
                var response = (TeacherBindStudentMessageResponse_S2C)__args[0];

                var manager = UnitManager.Instance;
                if (manager == null) return true;

                var student = manager.GetUnitByUID(response.studentUID);
                if (student == null) return true;

                var teacher = manager.GetUnitByUID(response.teacherUID);
                Vector3? source = teacher != null ? (Vector3?)teacher.Position : null;

                if (Vanish.TryNegateHit(student, source))
                {
                    Plugin.Log.LogInfo("[Vanish] teacher bind swallowed");
                    return false;
                }
            }
            catch (Exception e)
            {
                Plugin.Log.LogError(e);
            }
            return true;
        }
    }

    /// <summary>
    /// Server side of the bind skill: stop it before it is broadcast, so an unmodded student
    /// protected by the host's AnyStudent scope is never mounted on the pillar.
    /// </summary>
    [HarmonyPatch(typeof(SkillMessageHandler), nameof(SkillMessageHandler.OnTeacherBindStudentMessageRequest))]
    internal static class BindStudentRequestPatch
    {
        private static bool Prefix(object[] __args)
        {
            try
            {
                if (__args == null || __args.Length < 2) return true;
                var request = (TeacherBindStudentMessageRequest_C2S)__args[1];

                var manager = UnitManager.Instance;
                if (manager == null) return true;

                var student = manager.GetUnitByUID(request.studentUID);
                if (student == null) return true;

                var teacher = manager.GetUnitByUID(request.teacherUID);
                Vector3? source = teacher != null ? (Vector3?)teacher.Position : null;

                if (Vanish.TryNegateHit(student, source))
                {
                    Plugin.Log.LogInfo("[Vanish] bind request swallowed (host)");
                    return false;
                }
            }
            catch (Exception e)
            {
                Plugin.Log.LogError(e);
            }
            return true;
        }
    }

    /// <summary>
    /// The host is authoritative for controls. A modded client's normal/perfect FX request
    /// doubles as "I am phasing": mark the UID so GetStun/ApplyStun/ink/taser/catch are
    /// swallowed server-side instead of broadcasting a stun the client locally ignored.
    /// </summary>
    [HarmonyPatch(typeof(UnitMessageHandler), nameof(UnitMessageHandler.OnSpawnFxSyncRequest))]
    internal static class RemoteVanishMarkPatch
    {
        private static void Postfix(object[] __args)
        {
            try
            {
                if (__args == null || __args.Length < 2) return;
                var request = (SpawnFxSyncRequest_C2S)__args[1];

                var manager = UnitManager.Instance;
                if (manager == null) return;
                if (request.CreaterUID == manager.localPlayerUID) return;

                if (request.EffectId == MusicPlayer.RequestFxId)
                {
                    MusicPlayer.HandleRequest(request.CreaterUID, Mathf.RoundToInt(request.BornPosition.x));
                    return;
                }

                if (request.EffectId == Vanish.FormatFxId)
                {
                    Vanish.HandleFormatPacket(request.CreaterUID, request.BornPosition, request.BornRotation);
                    return;
                }

                if (request.EffectId == Fireball.RequestId)
                {
                    Vector3 dir = Quaternion.Euler(request.BornRotation) * Vector3.forward;
                    Fireball.HandleRequest(request.CreaterUID, request.BornPosition, dir);
                    return;
                }

                if (request.EffectId == Vanish.ConfigRequestId)
                {
                    Vanish.SendHostConfig();
                    return;
                }

                if (request.EffectId == EyeEffect.NormalId)
                    Vanish.MarkRemoteProtected(request.CreaterUID, ModConfig.NormalDuration.Value + 0.35f);
                else if (request.EffectId == EyeEffect.PerfectIdA || request.EffectId == EyeEffect.PerfectIdB)
                {
                    Vanish.MarkRemoteProtected(request.CreaterUID, ModConfig.PerfectDuration.Value + 0.35f);
                    Vanish.BroadcastPerfectTip(request.CreaterUID);
                }
            }
            catch (Exception e)
            {
                Plugin.Log.LogWarning("[Vanish] remote mark failed: " + e.Message);
            }
        }
    }

    /// <summary>Teacher grabbing a student. Triggers / blocks the phase.</summary>
    [HarmonyPatch(typeof(CatchComponent), nameof(CatchComponent.CatchUnit))]
    internal static class CatchPatch
    {
        private static bool Prefix(CatchComponent __instance, Unit unit)
        {
            if (!ModConfig.BlockCatch.Value) return true;
            try
            {
                var catcher = __instance.owner;
                Vector3? source = catcher != null ? (Vector3?)catcher.Position : null;
                if (Vanish.TryNegateHit(unit, source))
                {
                    Plugin.Log.LogInfo("[Vanish] grab blocked");
                    return false;
                }
            }
            catch (Exception e)
            {
                Plugin.Log.LogError(e);
            }
            return true;
        }
    }

    /// <summary>
    /// Final "being controlled" hook: bind pillars and arrest skills call OnGetCatched directly,
    /// without going through CatchComponent.CatchUnit. Friendly carries are left alone.
    /// </summary>
    [HarmonyPatch(typeof(BeCatchedComponent), nameof(BeCatchedComponent.OnGetCatched))]
    internal static class BeCatchedPatch
    {
        private static bool Prefix(BeCatchedComponent __instance, Unit unit)
        {
            try
            {
                if (unit == null) return true;
                bool control = unit.IsTeacher || unit.GetComponent<PunishPillarComponent>() != null;
                if (!control) return true;

                if (Vanish.TryNegateHit(__instance.owner, unit.Position))
                {
                    Plugin.Log.LogInfo("[Vanish] catch/bind swallowed (OnGetCatched)");
                    return false;
                }
            }
            catch (Exception e)
            {
                Plugin.Log.LogError(e);
            }
            return true;
        }
    }

    /// <summary>Ink on the screen. Ignored while phasing.</summary>
    [HarmonyPatch(typeof(InkScreenComponent), nameof(InkScreenComponent.ApplyInk))]
    internal static class InkPatch
    {
        private static bool Prefix(InkScreenComponent __instance, float seconds, string textureResource, float? fadeStartRatio)
        {
            if (!ModConfig.BlockInk.Value) return true;
            try
            {
                if (Vanish.Invincible && Vanish.IsTarget(__instance.owner))
                {
                    Plugin.Log.LogInfo("[Vanish] ink blocked");
                    return false;
                }
            }
            catch (Exception e)
            {
                Plugin.Log.LogError(e);
            }
            return true;
        }
    }

    /// <summary>Teacher gets hit by student stuns (chalk/shock/etc.) through a separate component.</summary>
    [HarmonyPatch(typeof(TeacherStunComponent), nameof(TeacherStunComponent.GetStun))]
    internal static class TeacherStunGetPatch
    {
        private static bool Prefix(TeacherStunComponent __instance)
        {
            try
            {
                if (Vanish.TryNegateHit(__instance.owner))
                {
                    Plugin.Log.LogInfo("[Vanish] teacher stun swallowed");
                    return false;
                }
            }
            catch (Exception e)
            {
                Plugin.Log.LogError(e);
            }
            return true;
        }
    }

    [HarmonyPatch(typeof(TeacherStunComponent), "ApplyStun")]
    internal static class TeacherStunApplyPatch
    {
        private static bool Prefix(TeacherStunComponent __instance)
        {
            try
            {
                if (Vanish.TryNegateHit(__instance.owner))
                {
                    Plugin.Log.LogInfo("[Vanish] teacher ApplyStun swallowed");
                    return false;
                }
            }
            catch (Exception e)
            {
                Plugin.Log.LogError(e);
            }
            return true;
        }
    }

    /// <summary>Banana peel makes the teacher slip; treat it as a control too.</summary>
    [HarmonyPatch(typeof(TeacherStunComponent), nameof(TeacherStunComponent.GetSlip))]
    internal static class TeacherSlipPatch
    {
        private static bool Prefix(TeacherStunComponent __instance)
        {
            try
            {
                if (Vanish.TryNegateHit(__instance.owner))
                {
                    Plugin.Log.LogInfo("[Vanish] teacher slip swallowed");
                    return false;
                }
            }
            catch (Exception e)
            {
                Plugin.Log.LogError(e);
            }
            return true;
        }
    }

    /// <summary>Host side of ink: swallow before the ink state is broadcast to every client.</summary>
    [HarmonyPatch(typeof(UnitMessageHandler), "OnInkHit")]
    internal static class InkHitPatch
    {
        private static bool Prefix(object[] __args)
        {
            try
            {
                if (__args == null || __args.Length < 2) return true;
                var hit = (InkHitMessage)__args[1];

                var manager = UnitManager.Instance;
                if (manager == null) return true;
                var target = manager.GetUnitByUID(hit.targetUID);
                if (target == null) return true;

                if (Vanish.TryNegateHit(target))
                {
                    Plugin.Log.LogInfo("[Vanish] ink hit swallowed (host)");
                    return false;
                }
            }
            catch (Exception e)
            {
                Plugin.Log.LogError(e);
            }
            return true;
        }
    }

    /// <summary>Host side of the taser/dart impact: suppress before the hit is replicated.</summary>
    [HarmonyPatch(typeof(UnitMessageHandler), "OnTaserImpact")]
    internal static class TaserImpactPatch
    {
        private static bool Prefix(object[] __args)
        {
            try
            {
                if (__args == null || __args.Length < 2) return true;
                var impact = (TaserImpact_C2S)__args[1];

                var manager = UnitManager.Instance;
                if (manager == null) return true;
                var target = manager.GetUnitByUID(impact.targetUID);
                if (target == null) return true;

                if (Vanish.TryNegateHit(target))
                {
                    Plugin.Log.LogInfo("[Vanish] taser impact swallowed (host)");
                    return false;
                }
            }
            catch (Exception e)
            {
                Plugin.Log.LogError(e);
            }
            return true;
        }
    }

    /// <summary>
    /// Receives the host's eye sync. Unknown cfg ids are harmless for unmodded clients (the game
    /// logs and skips them), while modded clients replace the default spawn with the eye.
    /// </summary>
    [HarmonyPatch(typeof(FxManager), "SpawnFx",
        new Type[] { typeof(int), typeof(Vector3), typeof(Vector3), typeof(ulong), typeof(Transform), typeof(FxManager.OnFxCreated) })]
    internal static class EyeSpawnPatch
    {
        private static bool Prefix(int cfgID, Vector3 pos, Vector3 rotation, ulong owerUID)
        {
            if (cfgID == Fireball.StunFxId)
            {
                var manager = UnitManager.Instance;
                var teacher = manager != null ? manager.GetUnitByUID(owerUID) : null;
                Fireball.ApplyTeacherStun(teacher, ModConfig.FireballStunDuration.Value);
                return false;
            }
            if (cfgID == Fireball.RequestId) return false;
            if (cfgID == Fireball.SoundFxId)
            {
                Fireball.PlayExplosionSound(pos);
                return false;
            }
            if (cfgID == Fireball.SpawnFxId)
            {
                Fireball.SpawnVisual(pos, rotation, owerUID);
                return false;
            }
            if (cfgID == Fireball.BurstFxId)
            {
                Fireball.SpawnSmoke(pos);
                return false;
            }

            if (cfgID == Vanish.ConfigIdA || cfgID == Vanish.ConfigIdB || cfgID == Vanish.ConfigIdC)
            {
                Vanish.ReceiveHostConfig(cfgID, rotation);
                return false;
            }
            if (cfgID == MusicPlayer.RequestFxId) return false;
            if (cfgID == MusicPlayer.PlayFxId)
            {
                MusicPlayer.HandlePlay(Mathf.RoundToInt(pos.x));
                return false;
            }
            if (cfgID == Vanish.ConfigRequestId) return false;
            if (cfgID == Vanish.FormatFxId) return false;

            bool normal = cfgID == EyeEffect.NormalId;
            bool perfect = cfgID == EyeEffect.PerfectIdA || cfgID == EyeEffect.PerfectIdB;
            if (!normal && !perfect) return true;

            try
            {
                var manager = UnitManager.Instance;
                var unit = manager != null ? manager.GetUnitByUID(owerUID) : null;
                if (unit != null && !unit.isLocalPlayer)
                {
                    if (normal)
                    {
                        Vanish.MarkRemoteProtected(unit.UID, ModConfig.NormalDuration.Value + 0.35f);
                        if (ModConfig.ShowEye.Value) EyeEffect.PlayNormal(unit, rotation, false);
                        EyeEffect.PlayNormalSoundAt(unit.transform.position + Vector3.up * 1.2f);
                    }
                    else
                    {
                        Vanish.MarkRemoteProtected(unit.UID, ModConfig.PerfectDuration.Value + 0.35f);
                        if (ModConfig.ShowEye.Value) EyeEffect.Play(unit, rotation);
                        EyeEffect.PlayPerfectSoundAt(unit.transform.position + Vector3.up * 1.2f,
                            cfgID == EyeEffect.PerfectIdB);
                        Driver.PlayVisuals(unit, ModConfig.PerfectDuration.Value);
                    }
                }
                else if (unit == null)
                {
                    Plugin.Log.LogWarning("[Vanish] eye spawn: unit not found for uid " + owerUID);
                }
            }
            catch (Exception e)
            {
                Plugin.Log.LogWarning("[Vanish] eye spawn failed: " + e.Message);
            }

            return false;
        }
    }

    /// <summary>
    /// The game destroys the BepInEx manager object during the first scene load, so the
    /// plugin cannot rely on its own MonoBehaviour for a tick. UpdateManager.Update is the
    /// game's central per-frame dispatcher; patching it keeps the mod alive.
    /// </summary>
    [HarmonyPatch(typeof(UpdateManager), "Update")]
    internal static class UpdateManagerPatch
    {
        private static void Postfix()
        {
            try
            {
                Driver.Tick();
            }
            catch (Exception e)
            {
                Plugin.Log.LogError(e);
            }
        }
    }

    /// <summary>Speed buff: multiply the final movement speed while phasing.</summary>
    [HarmonyPatch(typeof(InputComponent), nameof(InputComponent.GetCurrentMoveSpeed))]
    internal static class SpeedPatch
    {
        private static void Postfix(InputComponent __instance, ref float __result)
        {
            try
            {
                if (SettingsPanel.IsOpen && Vanish.IsLocalTarget(__instance.owner))
                {
                    __result = 0f;
                    return;
                }

                float factor = Vanish.SpeedFactor;
                if (factor > 1.0001f && Vanish.IsLocalTarget(__instance.owner))
                    __result *= factor;
            }
            catch (Exception e)
            {
                Plugin.Log.LogError(e);
            }
        }
    }
}
