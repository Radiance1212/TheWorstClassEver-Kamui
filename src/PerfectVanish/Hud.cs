using UnityEngine;

namespace PerfectVanish
{
    /// <summary>Tiny OnGUI HUD: current mode, cooldown and remaining phase time.</summary>
    internal class Hud : MonoBehaviour
    {
        public static bool Visible = true;

        private static string _toast;
        private static float _toastUntil;

        private GUIStyle _style;

        public static void Toast(string message)
        {
            _toast = message;
            _toastUntil = Time.unscaledTime + 2f;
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

            GUI.color = Color.white;
        }
    }
}
