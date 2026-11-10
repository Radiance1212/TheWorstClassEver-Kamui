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
    /// Server relay for client-triggered eyes: the sync request already reaches the host, so
    /// the host also broadcasts the perfect line. Unmodded clients see the text, modded ones
    /// see the eye.
    /// </summary>
    [HarmonyPatch(typeof(UnitMessageHandler), nameof(UnitMessageHandler.OnSpawnFxSyncRequest))]
    internal static class EyeSyncRelayPatch
    {
        private static void Postfix(object[] __args)
        {
            try
            {
                if (__args == null || __args.Length < 2) return;
                var request = (SpawnFxSyncRequest_C2S)__args[1];
                if (request.EffectId != EyeEffect.PerfectIdA && request.EffectId != EyeEffect.PerfectIdB) return;
                Vanish.RelayAnnounce(request.CreaterUID);
            }
            catch (Exception e)
            {
                Plugin.Log.LogWarning("[Vanish] eye relay failed: " + e.Message);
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

    /// <summary>
    /// Receives the host's eye sync. Unknown cfg ids are harmless for unmodded clients (the game
    /// logs and skips them), while modded clients replace the default spawn with the eye.
    /// </summary>
    [HarmonyPatch(typeof(FxManager), "SpawnFx",
        new Type[] { typeof(int), typeof(Vector3), typeof(Vector3), typeof(ulong), typeof(Transform), typeof(FxManager.OnFxCreated) })]
    internal static class EyeSpawnPatch
    {
        private static bool Prefix(int cfgID, Vector3 rotation, ulong owerUID)
        {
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
                        EyeEffect.PlayNormal(unit, rotation, false);
                        EyeEffect.PlayNormalSoundAt(unit.transform.position + Vector3.up * 1.2f);
                    }
                    else
                    {
                        EyeEffect.Play(unit, rotation);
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
