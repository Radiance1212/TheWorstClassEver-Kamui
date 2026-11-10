using System;
using UnityEngine;

namespace PerfectVanish
{
    /// <summary>Reads keys from the legacy Input Manager, falling back to Rewired's keyboard polling.</summary>
    internal static class InputWatcher
    {
        private static bool _legacy = true;

        public static bool Down(KeyCode key)
        {
            if (_legacy)
            {
                try
                {
                    return Input.GetKeyDown(key);
                }
                catch
                {
                    _legacy = false;
                    Plugin.Log.LogInfo("[Vanish] legacy Input unavailable, using Rewired");
                }
            }

            try
            {
                var keyboard = Rewired.ReInput.controllers.Keyboard;
                return keyboard != null && keyboard.GetKeyDown(key);
            }
            catch
            {
                return false;
            }
        }
    }
}
