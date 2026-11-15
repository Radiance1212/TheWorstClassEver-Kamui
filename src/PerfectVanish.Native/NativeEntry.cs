using System;
using System.IO;
using System.Reflection;
using BepInEx;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;
using WorstClassEver.ModAPI;

namespace PerfectVanish
{
    /// <summary>
    /// Native ModAPI entry point: the official Workshop loader instantiates this type from
    /// mod.json, then hands us the package and config directories. Harmony is bundled next to
    /// this DLL and loaded before the patch classes are JIT-compiled.
    /// </summary>
    public class NativeEntry : IMod
    {
        public void OnLoad(ModContext context)
        {
            Paths.PluginPath = context.ModDirectory;
            Plugin.Log = new ManualLogSource(s =>
            {
                try { context.Log(s); } catch { }
            });

            try
            {
                string cfg = Path.Combine(context.ConfigDirectory, "com.deepseek.perfectvanish.cfg");
                ModConfig.Init(new BepInEx.Configuration.ConfigFile(cfg));

                string harmony = Path.Combine(context.ModDirectory, "0Harmony.dll");
                if (File.Exists(harmony))
                {
                    try { Assembly.LoadFrom(harmony); }
                    catch (Exception e) { Plugin.Log.LogWarning("[Vanish] Harmony load: " + e.Message); }
                }

                ApplyPatches();

                Driver.Ensure();
                if (ModConfig.DebugMenuOnStart.Value) SettingsPanel.Toggle();

                Plugin.Log.LogInfo($"[Vanish] native loaded  scope={ModConfig.Scope.Value} mode={ModConfig.Mode.Value}");
            }
            catch (Exception e)
            {
                Plugin.Log.LogError("[Vanish] native load failed: " + e);
            }
        }

        // Kept in a separate method so OnLoad's JIT does not need HarmonyLib before the
        // bundled 0Harmony.dll has been loaded from the package folder.
        private static void ApplyPatches()
        {
            HarmonyBootstrap.Apply();
        }
    }

    internal static class HarmonyBootstrap
    {
        public static void Apply()
        {
            var harmony = new Harmony(Plugin.Guid);
            int ok = 0, failed = 0;

            foreach (var type in typeof(NativeEntry).Assembly.GetTypes())
            {
                if (type.GetCustomAttributes(typeof(HarmonyPatch), true).Length == 0) continue;

                try
                {
                    harmony.CreateClassProcessor(type).Patch();
                    ok++;
                }
                catch (Exception e)
                {
                    failed++;
                    Plugin.Log.LogError($"[Vanish] patch {type.Name} failed: {e.Message}");
                }
            }

            Plugin.Log.LogInfo($"[Vanish] native Harmony patches applied ({ok} ok, {failed} failed)");
        }
    }
}
