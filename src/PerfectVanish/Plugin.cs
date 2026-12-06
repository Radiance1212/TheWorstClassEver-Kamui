using System;
using BepInEx;
using BepInEx.Logging;
using HarmonyLib;

namespace PerfectVanish
{
    [BepInPlugin(Guid, "Perfect Vanish", "0.3.1")]
    public class Plugin : BaseUnityPlugin
    {
        public const string Guid = "com.deepseek.perfectvanish";

        public static ManualLogSource Log;
        public static Plugin Instance;

        private Harmony _harmony;

        private void Awake()
        {
            Instance = this;
            Log = Logger;
            ModConfig.Init(Config);

            _harmony = new Harmony(Guid);
            int applied = 0, failed = 0;
            foreach (var type in typeof(Plugin).Assembly.GetTypes())
            {
                if (type.GetCustomAttributes(typeof(HarmonyPatch), true).Length == 0) continue;
                try
                {
                    _harmony.CreateClassProcessor(type).Patch();
                    applied++;
                }
                catch (Exception e)
                {
                    failed++;
                    Log.LogError($"[Vanish] patch {type.Name} failed: {e.Message}");
                }
            }
            Log.LogInfo($"[Vanish] Harmony patches applied ({applied} ok, {failed} failed)");

            Driver.Ensure();
            if (ModConfig.DebugMenuOnStart.Value) SettingsPanel.Toggle();

            Log.LogInfo($"[Vanish] loaded  scope={ModConfig.Scope.Value} mode={ModConfig.Mode.Value}");
        }
    }
}
