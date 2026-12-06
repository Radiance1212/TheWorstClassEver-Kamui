using UnityEngine;

namespace PerfectVanish
{
    /// <summary>Tiny OnGUI HUD: current mode, cooldown and remaining phase time.</summary>
    internal class Hud : MonoBehaviour
    {
        public static bool Visible = true;

        private static string _toast;
        private static float _toastUntil;
        private static string _topToast;
        private static float _topToastUntil;

        private GUIStyle _style;
        private GUIStyle _topStyle;

        public static void Toast(string message)
        {
            _toast = message;
            _toastUntil = Time.unscaledTime + 2f;
        }

        /// <summary>Perfect-vanish line: top-centre, per-client text, separate from the normal toast.</summary>
        public static void ToastTop(string message)
        {
            _topToast = message;
            _topToastUntil = Time.unscaledTime + 3f;
        }

        private void OnGUI()
        {
            if (!Visible || !ModConfig.Enabled.Value) return;

            if (_style == null)
            {
                _style = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 15,
                    fontStyle = FontStyle.Bold
                };
            }

            string text = "[Vanish] " + ModConfig.Mode.Value;
            if (Vanish.CooldownLeft > 0.01f) text += $"  CD {Vanish.CooldownLeft:F1}s";
            if (Vanish.Invincible) text += $"  ACTIVE {Vanish.Remaining:F1}s";

            GUI.color = Color.black;
            GUI.Label(new Rect(13, 11, 500, 22), text, _style);

            GUI.color = Vanish.Invincible ? new Color(0.55f, 1f, 0.95f) : Color.white;
            GUI.Label(new Rect(12, 10, 500, 22), text, _style);

            if (_toast != null && Time.unscaledTime < _toastUntil)
            {
                GUI.color = new Color(1f, 0.9f, 0.4f);
                GUI.Label(new Rect(12, 34, 500, 22), _toast, _style);
            }

            if (_topToast != null && Time.unscaledTime < _topToastUntil)
            {
                if (_topStyle == null)
                {
                    _topStyle = new GUIStyle(GUI.skin.label)
                    {
                        fontSize = 26,
                        fontStyle = FontStyle.Bold,
                        alignment = TextAnchor.MiddleCenter
                    };
                }

                var rect = new Rect((Screen.width - 900f) * 0.5f, 42f, 900f, 46f);

                GUI.color = Color.black;
                GUI.Label(new Rect(rect.x + 2f, rect.y + 2f, rect.width, rect.height), _topToast, _topStyle);

                GUI.color = new Color(1f, 0.88f, 0.35f);
                GUI.Label(rect, _topToast, _topStyle);
            }

            GUI.color = Color.white;
        }
    }
}
