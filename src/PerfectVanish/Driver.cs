using System;
using UnityEngine;

namespace PerfectVanish
{
    /// <summary>
    /// Owns the local visuals/HUD and the per-frame tick. Deliberately independent from the
    /// BepInEx plugin GameObject: that object is destroyed by this game during the
    /// first scene load, so everything is recreated on demand from UpdateManager.
    /// </summary>
    internal static class Driver
    {
        public static GameObject Root;
        public static VanishVisuals Visuals;

        private static Hud _hud;
        private static int _recreateCount;
        private static bool _autoPreviewed;
        private static bool _shotDone;
        private static float _shotAt;

        public static void Ensure()
        {
            if (Root != null) return;

            try
            {
                Root = new GameObject("PerfectVanishRoot");
                UnityEngine.Object.DontDestroyOnLoad(Root);
                Visuals = Root.AddComponent<VanishVisuals>();
                _hud = Root.AddComponent<Hud>();
                _recreateCount++;
                Plugin.Log.LogInfo($"[Vanish] driver created (x{_recreateCount})");
            }
            catch (Exception e)
            {
                Plugin.Log.LogError("[Vanish] driver create failed: " + e);
            }
        }

        public static void Tick()
        {
            Ensure();
            if (Root == null) return;

            VanishVisuals.SafetyRestore();
            Vanish.TickRound();
            Vanish.TickHostConfig();
            Vanish.TickFormatSync();

            if (InputWatcher.Down(ModConfig.MenuKey.Value)) SettingsPanel.Toggle();
            if (SettingsPanel.IsOpen) return;

            if (InputWatcher.Down(ModConfig.ToggleKey.Value)) ToggleMod();
            if (!ModConfig.Enabled.Value) return;

            if (InputWatcher.Down(ModConfig.ModeKey.Value)) CycleMode();
            if (InputWatcher.Down(ModConfig.ActivateKey.Value)) Vanish.PressKey();
            if (InputWatcher.Down(ModConfig.FireballKey.Value)) Fireball.Cast();
            if (InputWatcher.Down(ModConfig.PreviewKey.Value)) Vanish.Activate(VanishKind.Perfect, null, true, null, false);
            if (InputWatcher.Down(ModConfig.HudKey.Value)) Hud.Visible = !Hud.Visible;
            if (InputWatcher.Down(KeyCode.F10)) Vanish.TestBroadcast();
            if (InputWatcher.Down(ModConfig.DebugEyeKey.Value)) Vanish.PreviewEyeLocal();

            if (ModConfig.DebugAutoPreview.Value > 0f && !_autoPreviewed &&
                Time.realtimeSinceStartup > ModConfig.DebugAutoPreview.Value)
            {
                _autoPreviewed = true;
                Vanish.Activate(VanishKind.Perfect, null, true, null, false);
                _shotAt = Time.realtimeSinceStartup + 1.2f;
            }

            if (_autoPreviewed && !_shotDone && ModConfig.DebugScreenshot.Value &&
                Time.realtimeSinceStartup >= _shotAt)
            {
                _shotDone = true;
                var dir = System.IO.Path.Combine(BepInEx.Paths.PluginPath, "PerfectVanish");
                UnityEngine.ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(dir, "preview.png"));
                Plugin.Log.LogInfo("[Vanish] screenshot requested");
            }
        }

        public static void PlayVisuals(Unit unit, float duration)
        {
            Ensure();
            Visuals?.Begin(unit, duration);
        }

        public static void StopVisuals()
        {
            if (Visuals != null) Visuals.End();
        }

        /// <summary>
        /// Instantly turns the whole mod on/off and writes the choice back to the cfg, so a
        /// half-finished build can stay invisible until it is deliberately switched on.
        /// </summary>
        private static void ToggleMod()
        {
            bool on = !ModConfig.Enabled.Value;
            ModConfig.Enabled.Value = on;

            if (on)
            {
                Plugin.Log.LogInfo("[Vanish] mod ON");
                Hud.Toast("MOD ON");
                return;
            }

            Vanish.Clear();
            Plugin.Log.LogInfo("[Vanish] mod OFF (hidden, no interception)");
        }

        private static void CycleMode()
        {
            var next = (VanishMode)(((int)ModConfig.Mode.Value + 1) % 3);
            ModConfig.Mode.Value = next;
            Hud.Toast("MODE: " + next);
            Plugin.Log.LogInfo("[Vanish] mode -> " + next);
        }
    }
}
