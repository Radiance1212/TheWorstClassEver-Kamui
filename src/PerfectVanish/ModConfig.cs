using BepInEx.Configuration;
using UnityEngine;

namespace PerfectVanish
{
    public enum ScopeMode
    {
        LocalPlayer = 0,
        Whitelist = 1,
        AnyStudent = 2
    }

    public enum VanishMode
    {
        Auto = 0,
        Key = 1,
        KeyCooldown = 2
    }

    public enum FireballEffectVersion
    {
        Native = 0,
        Unity = 1,
        Both = 2
    }

    /// <summary>All tunables. Written to BepInEx/config/com.deepseek.perfectvanish.cfg on first run.</summary>
    internal static class ModConfig
    {
        public static ConfigEntry<bool> Enabled;
        public static ConfigEntry<ScopeMode> Scope;
        public static ConfigEntry<string> SteamIds;
        public static ConfigEntry<KeyCode> ActivateKey;
        public static ConfigEntry<KeyCode> ModeKey;
        public static ConfigEntry<KeyCode> PreviewKey;
        public static ConfigEntry<KeyCode> HudKey;
        public static ConfigEntry<KeyCode> ToggleKey;
        public static ConfigEntry<KeyCode> MenuKey;

        public static ConfigEntry<VanishMode> Mode;
        public static ConfigEntry<float> PerfectDuration;
        public static ConfigEntry<float> NormalDuration;
        public static ConfigEntry<float> PerfectWindow;
        public static ConfigEntry<float> Cooldown;
        public static ConfigEntry<bool> AutoCooldownEnabled;

        public static ConfigEntry<float> NormalSpeedMultiplier;
        public static ConfigEntry<float> PerfectSpeedMultiplier;
        public static ConfigEntry<int> PerfectUsesPerRound;
        public static ConfigEntry<bool> BlockCatch;
        public static ConfigEntry<bool> BlockInk;

        public static ConfigEntry<bool> AnnounceNormal;
        public static ConfigEntry<string> AnnounceFormatNormal;
        public static ConfigEntry<bool> AnnouncePerfect;
        public static ConfigEntry<string> AnnounceFormatPerfect;
        public static ConfigEntry<float> CueCooldown;

        public static ConfigEntry<bool> ShowHud;
        public static ConfigEntry<int> MusicTrack;
        public static ConfigEntry<float> MusicVolume;

        public static ConfigEntry<bool> VisualsEnabled;
        public static ConfigEntry<bool> SlowMotion;
        public static ConfigEntry<float> SlowScale;
        public static ConfigEntry<float> SlowDuration;
        public static ConfigEntry<float> DarkenAlpha;
        public static ConfigEntry<bool> Glow;
        public static ConfigEntry<string> GlowColor;

        public static ConfigEntry<bool> ShowEye;
        public static ConfigEntry<float> EyeScale;
        public static ConfigEntry<float> EyeOpacity;
        public static ConfigEntry<bool> EyeSound;
        public static ConfigEntry<float> EyeVolume;

        public static ConfigEntry<float> DebugAutoPreview;
        public static ConfigEntry<bool> DebugScreenshot;
        public static ConfigEntry<bool> DebugMenuOnStart;

        public static ConfigEntry<KeyCode> FireballKey;
        public static ConfigEntry<float> FireballCooldown;
        public static ConfigEntry<float> FireballSpeed;
        public static ConfigEntry<float> FireballStunDuration;
        public static ConfigEntry<float> FireballRadius;
        public static ConfigEntry<FireballEffectVersion> FireballEffect;

        public static void Init(ConfigFile cfg)
        {
            Enabled = cfg.Bind("General", "Enabled", false,
                "Master switch. Off = no HUD, no video/visuals, no hit interception, no broadcast. Toggle in game with ToggleKey.");
            Scope = cfg.Bind("General", "Scope", ScopeMode.LocalPlayer,
                "LocalPlayer = only the unit you control. Whitelist = listed SteamIDs. AnyStudent = every player student in the room.");
            SteamIds = cfg.Bind("General", "SteamIds", "",
                "Comma separated SteamID64 values, used when Scope = Whitelist.");
            ActivateKey = cfg.Bind("General", "ActivateKey", KeyCode.V, "Perfect Vanish key (Key / KeyCooldown modes).");
            ModeKey = cfg.Bind("General", "ModeKey", KeyCode.F7, "Cycle Auto -> Key -> KeyCooldown in game.");
            PreviewKey = cfg.Bind("General", "PreviewKey", KeyCode.F8, "Play the full effect once and broadcast, for tuning.");
            HudKey = cfg.Bind("General", "HudKey", KeyCode.F9, "Toggle the HUD.");
            ToggleKey = cfg.Bind("General", "ToggleKey", KeyCode.F6,
                "Turn the whole mod on/off at runtime. Off is the default on a fresh install.");
            MenuKey = cfg.Bind("General", "MenuKey", KeyCode.F10, "Open/close the in-game settings page. Default F10.");

            // Migrate the old F5 menu key to the new F10 default.
            if (MenuKey.Value == KeyCode.F5) MenuKey.Value = KeyCode.F10;

            Mode = cfg.Bind("Timing", "Mode", VanishMode.Auto,
                "Auto = trigger on every hit. Key = press to phase. KeyCooldown = press, then cooldown.");
            PerfectDuration = cfg.Bind("Timing", "PerfectDuration", 3f, "Invincibility + speed duration after a perfect vanish (seconds).");
            NormalDuration = cfg.Bind("Timing", "NormalDuration", 1.5f, "Duration when you phase without being hit (seconds).");
            PerfectWindow = cfg.Bind("Timing", "PerfectWindow", 0.3f, "How long after pressing the key a hit still counts as perfect (seconds).");
            Cooldown = cfg.Bind("Timing", "Cooldown", 8f, "Cooldown in KeyCooldown mode (seconds).");
            AutoCooldownEnabled = cfg.Bind("Timing", "AutoCooldownEnabled", false, "Apply the cooldown in Auto mode too.");

            NormalSpeedMultiplier = cfg.Bind("Effects", "NormalSpeedMultiplier", 1.2f, "Movement speed multiplier during a normal phase.");
            PerfectSpeedMultiplier = cfg.Bind("Effects", "PerfectSpeedMultiplier", 1.5f, "Movement speed multiplier during a perfect phase.");
            PerfectUsesPerRound = cfg.Bind("Effects", "PerfectUsesPerRound", 0, "Perfect vanishes allowed per round. 0 = unlimited.");
            BlockCatch = cfg.Bind("Effects", "BlockCatch", true, "Also prevent the teacher from grabbing/binding during the phase.");
            BlockInk = cfg.Bind("Effects", "BlockInk", true, "Also ignore ink screen effects during the phase.");

            AnnounceNormal = cfg.Bind("Multiplayer", "AnnounceNormal", true,
                "Host only: broadcast a notification when you release a normal vanish.");
            AnnounceFormatNormal = cfg.Bind("Multiplayer", "AnnounceFormatNormal", "{0} 虚化",
                "Normal vanish broadcast text. {0} = player name. Empty = no broadcast.");
            AnnouncePerfect = cfg.Bind("Multiplayer", "AnnouncePerfect", true,
                "Host only: broadcast a notification when the vanish becomes perfect.");
            AnnounceFormatPerfect = cfg.Bind("Multiplayer", "AnnounceFormatPerfect", "{0} 完美虚化！",
                "Perfect vanish broadcast text. {0} = player name. Empty = no broadcast.");
            CueCooldown = cfg.Bind("Multiplayer", "CueCooldown", 2f,
                "Minimum seconds between two automatic announcements. Manual keys (F8/F10) always bypass this.");

            VisualsEnabled = cfg.Bind("Visual", "VisualsEnabled", true, "Enable the Kamui look (slow motion, darkening, glow).");
            SlowMotion = cfg.Bind("Visual", "SlowMotion", true, "Global time dilation on trigger.");
            SlowScale = cfg.Bind("Visual", "SlowScale", 0.35f, "Time scale during the slow motion (1 = normal).");
            SlowDuration = cfg.Bind("Visual", "SlowDuration", 0.6f, "How long the slow motion lasts before easing back (seconds).");
            DarkenAlpha = cfg.Bind("Visual", "DarkenAlpha", 0.5f, "How dark the screen gets (0..1).");
            Glow = cfg.Bind("Visual", "Glow", true, "Purple light on the phasing character.");
            GlowColor = cfg.Bind("Visual", "GlowColor", "#B85CFF", "Glow colour as HTML hex.");

            ShowEye = cfg.Bind("Visual", "EyeEffect", true,
                "Host only: broadcast the Sharingan on the phasing player. Everyone else sees it; you never see it on yourself.");
            EyeScale = cfg.Bind("Visual", "EyeScale", 1.25f,
                "Eye diameter relative to the character model (1 = model sized, 1.25 = one size bigger).");
            EyeOpacity = cfg.Bind("Visual", "EyeOpacity", 1f, "Opacity of the eye 0..1.");
            EyeSound = cfg.Bind("Visual", "EyeSound", true, "Play the eye sound when the effect appears.");
            EyeVolume = cfg.Bind("Visual", "EyeVolume", 0.8f, "Eye sound volume 0..1.");

            ShowHud = cfg.Bind("UI", "ShowHud", true, "Show mode / cooldown HUD.");
            MusicTrack = cfg.Bind("Music", "Track", 0, "Selected music track index (0-7).");
            MusicVolume = cfg.Bind("Music", "Volume", 0.7f, "Music volume 0..1.");

            DebugAutoPreview = cfg.Bind("Debug", "AutoPreviewAfter", 0f,
                "Seconds after launch to trigger a preview automatically. 0 = off.");
            DebugScreenshot = cfg.Bind("Debug", "Screenshot", false,
                "Save preview.png into the plugin folder when AutoPreviewAfter fires (for testing).");
            DebugMenuOnStart = cfg.Bind("Debug", "MenuOnStart", false,
                "Open the settings page once at launch (for UI testing).");

            FireballKey = cfg.Bind("Fireball", "Key", KeyCode.R, "Prototype fireball key (host only).");
            FireballCooldown = cfg.Bind("Fireball", "Cooldown", 5f, "Fireball cooldown in seconds.");
            FireballSpeed = cfg.Bind("Fireball", "Speed", 24f, "Fireball travel speed.");
            FireballStunDuration = cfg.Bind("Fireball", "StunDuration", 3f, "Teacher stun duration on hit (seconds).");
            FireballRadius = cfg.Bind("Fireball", "Radius", 4f, "Explosion stun radius.");
            FireballEffect = cfg.Bind("Fireball", "EffectVersion", FireballEffectVersion.Both,
                "Native = game bubblegum/smoke assets (visible to unmodded clients); Unity = red sphere + orange particles (modded only); Both = native for everyone plus Unity overlay.");
        }
    }
}
