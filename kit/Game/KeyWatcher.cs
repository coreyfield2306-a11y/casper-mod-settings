using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CasperSettings
{
    /// <summary>Opens the window on its hotkey (host copy only) and reads the key a player presses for a hotkey setting.</summary>
    internal sealed class KeyWatcher : MonoBehaviour
    {
        // Shared by all copies, so the window's hotkey does not fire while any of them is waiting for a key.
        private const string CapturingSlot = "casper.mod-settings.capturing";
        private static Action<string> s_onKey;
        private bool _host;
        private float _nextHostCheck;

        internal static bool Capturing => s_onKey != null;

        /// <summary>The next key goes to onKey as text: "" for Backspace (no key), null for Esc (leave it).</summary>
        internal static void Capture(Action<string> onKey)
        {
            s_onKey = onKey;
            AppDomain.CurrentDomain.SetData(CapturingSlot, true);
        }

        private void Update()
        {
            var keyboard = Keyboard.current;
            if (keyboard == null) return;
            if (s_onKey != null) { ReadKey(keyboard); return; }
            if (Time.unscaledTime >= _nextHostCheck)
            {
                _host = ModSettings.Self != null && ModSettings.Self.IsHost;
                _nextHostCheck = Time.unscaledTime + 1f;
            }
            if (_host && !true.Equals(AppDomain.CurrentDomain.GetData(CapturingSlot)) && Pressed(keyboard, HostPage.Page.GetText(HostPage.OpenKey)))
                SettingsWindow.Toggle();
        }

        private static void ReadKey(Keyboard keyboard)
        {
            foreach (var control in keyboard.allKeys)
            {
                if (control == null || !control.wasPressedThisFrame || IsModifier(control.keyCode)) continue;
                string result =
                    control.keyCode == Key.Escape ? null :
                    control.keyCode == Key.Backspace ? "" :
                    new Hotkey
                    {
                        Ctrl = keyboard.ctrlKey.isPressed, Shift = keyboard.shiftKey.isPressed, Alt = keyboard.altKey.isPressed,
                        Key = control.keyCode.ToString(),
                    }.ToString();
                var onKey = s_onKey;
                s_onKey = null;
                AppDomain.CurrentDomain.SetData(CapturingSlot, false);
                onKey(result);
                return;
            }
        }

        private static bool IsModifier(Key k) =>
            k == Key.LeftCtrl || k == Key.RightCtrl || k == Key.LeftShift || k == Key.RightShift || k == Key.LeftAlt || k == Key.RightAlt
            || k == Key.LeftMeta || k == Key.RightMeta;

        /// <summary>True in the frame the hotkey goes down, with exactly its modifiers held.</summary>
        internal static bool Pressed(Keyboard keyboard, string hotkey) =>
            Hotkey.TryParse(hotkey, out var h) && Enum.TryParse(h.Key, out Key key) && key != Key.None
            && keyboard[key].wasPressedThisFrame
            && keyboard.ctrlKey.isPressed == h.Ctrl && keyboard.shiftKey.isPressed == h.Shift && keyboard.altKey.isPressed == h.Alt;
    }
}
