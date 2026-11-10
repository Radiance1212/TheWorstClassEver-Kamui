using System;
using UnityEngine;
using UnityEngine.UI;

namespace PerfectVanish
{
    /// <summary>
    /// The "Kamui" look: global slow motion, a darkened purple screen and a purple glow
    /// on the phasing unit. Everything is done with built-in components, no custom shader required.
    /// </summary>
    public class VanishVisuals : MonoBehaviour
    {
        private Canvas _canvas;
        private RawImage _darken;

        private Light _glow;
        private Transform _glowRoot;

        private bool _active;
        private float _start;
        private float _end;
        private float _slowUntil;
        private float _restoreUntil;
        private Color _glowColor = new Color(0.72f, 0.36f, 1f, 1f);

        private const int SortingOrder = 31500;

        // Time.timeScale is global state. If this component dies mid-effect (scene change,
        // driver rebuild) the game would stay in slow motion forever, so the hold is static
        // and gets released by a watchdog even when the instance is gone.
        private static bool _held;
        private static float _heldTimeScale = 1f;
        private static float _heldFixedDelta = 0.02f;
        private static float _holdDeadline;

        private void Awake()
        {
            BuildUi();
            ColorUtility.TryParseHtmlString(ModConfig.GlowColor.Value, out _glowColor);
        }

        private void BuildUi()
        {
            var canvasGo = new GameObject("PerfectVanishVisuals");
            canvasGo.transform.SetParent(transform, false);

            _canvas = canvasGo.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = SortingOrder;

            _darken = CreateFullscreenImage(canvasGo.transform, "Darken", new Color(0f, 0f, 0f, 0f));
        }

        private static RawImage CreateFullscreenImage(Transform parent, string name, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var image = go.AddComponent<RawImage>();
            image.raycastTarget = false;
            image.color = color;
            var rect = image.rectTransform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            return image;
        }

        public void Begin(Unit unit, float duration)
        {
            if (!ModConfig.VisualsEnabled.Value) return;

            _start = Time.unscaledTime;
            _end = _start + Mathf.Max(0.2f, duration);
            _active = true;

            if (ModConfig.SlowMotion.Value)
            {
                HoldTime(ModConfig.SlowScale.Value, ModConfig.SlowDuration.Value);
                _slowUntil = _start + Mathf.Max(0.05f, ModConfig.SlowDuration.Value);
                _restoreUntil = _slowUntil + 0.3f;
            }
            else
            {
                _slowUntil = 0f;
                _restoreUntil = 0f;
            }

            Attach(unit);
            Plugin.Log.LogInfo("[Vanish] visuals begin");
        }

        private static void HoldTime(float scale, float seconds)
        {
            if (!_held)
            {
                _heldTimeScale = Time.timeScale <= 0f ? 1f : Time.timeScale;
                _heldFixedDelta = Time.fixedDeltaTime;
                _held = true;
            }

            Time.timeScale = Mathf.Clamp(scale, 0.05f, 1f);
            Time.fixedDeltaTime = _heldFixedDelta * Time.timeScale;
            _holdDeadline = Time.unscaledTime + Mathf.Max(0.1f, seconds) + 2f;
        }

        private static void ReleaseTime()
        {
            if (!_held) return;
            Time.timeScale = _heldTimeScale;
            Time.fixedDeltaTime = _heldFixedDelta;
            _held = false;
            Plugin.Log.LogInfo($"[Vanish] time scale restored to {_heldTimeScale:F2}");
        }

        /// <summary>Called every frame by the driver; frees the time hold if the visuals died.</summary>
        public static void SafetyRestore()
        {
            if (_held && Time.unscaledTime > _holdDeadline)
            {
                ReleaseTime();
                Plugin.Log.LogWarning("[Vanish] time scale force-restored by watchdog");
            }
        }

        private void Attach(Unit unit)
        {
            Detach();

            if (unit == null || !ModConfig.Glow.Value) return;

            try
            {
                var glowGo = new GameObject("PerfectVanishGlow");
                _glowRoot = glowGo.transform;
                _glowRoot.SetParent(unit.transform, false);
                _glowRoot.localPosition = new Vector3(0f, 1.1f, 0f);

                _glow = glowGo.AddComponent<Light>();
                _glow.type = LightType.Point;
                _glow.color = _glowColor;
                _glow.range = 3.2f;
                _glow.intensity = 1.8f;
                _glow.shadows = LightShadows.None;
            }
            catch (Exception e)
            {
                Plugin.Log.LogWarning("[Vanish] visuals attach failed: " + e.Message);
            }
        }

        private void Detach()
        {
            if (_glowRoot != null)
            {
                Destroy(_glowRoot.gameObject);
                _glowRoot = null;
                _glow = null;
            }
        }

        private void Update()
        {
            if (!_active) return;

            float now = Time.unscaledTime;
            float remaining = _end - now;

            if (remaining <= 0f)
            {
                End();
                return;
            }

            float fadeIn = Mathf.Clamp01((now - _start) / 0.12f);
            float fadeOut = Mathf.Clamp01(remaining / 0.4f);
            float alpha = Mathf.Min(fadeIn, fadeOut);

            float darken = ModConfig.DarkenAlpha.Value * alpha;
            if (_darken != null)
                _darken.color = new Color(0.10f, 0.02f, 0.18f, darken);

            if (_glow != null)
                _glow.intensity = 1.7f + Mathf.Sin(now * 22f) * 0.6f;

            RestoreTimeScale(now);
        }

        private void RestoreTimeScale(float now)
        {
            if (_slowUntil <= 0f) return;
            if (now < _slowUntil) return;

            float span = _restoreUntil - _slowUntil;
            float t = span <= 0f ? 1f : Mathf.Clamp01((now - _slowUntil) / span);

            if (!_held)
            {
                _slowUntil = 0f;
                _restoreUntil = 0f;
                return;
            }

            Time.timeScale = Mathf.Lerp(ModConfig.SlowScale.Value, _heldTimeScale, t);
            Time.fixedDeltaTime = _heldFixedDelta * Time.timeScale;

            if (t >= 1f)
            {
                ReleaseTime();
                _slowUntil = 0f;
                _restoreUntil = 0f;
            }
        }

        public void End()
        {
            if (!_active) return;
            _active = false;

            ReleaseTime();
            _slowUntil = 0f;
            _restoreUntil = 0f;

            Detach();
            if (_darken != null)
                _darken.color = new Color(0f, 0f, 0f, 0f);
        }

        private void OnDisable()
        {
            End();
        }

        private void OnDestroy()
        {
            ReleaseTime();
        }
    }
}
