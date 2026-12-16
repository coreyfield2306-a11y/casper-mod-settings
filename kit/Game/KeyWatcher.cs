using System;
using TMPro;
using UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace CasperSettings
{
    /// <summary>Opens the window on its hotkey (host copy only) and reads the key a player presses for a hotkey setting.</summary>
    internal sealed class KeyWatcher : MonoBehaviour
    {
        // Shared by all copies, so the window's hotkey does not fire while any of them is waiting for a key.
        private const string CapturingSlot = "casper.mod-settings.capturing";
        private static Action<string> s_onKey;
        private static Behaviour s_asker;
        internal SettingsPage Page;
        private bool _host;
        private float _nextHostCheck;

        /// <summary>The next key goes to onKey as text: "" for Backspace (no key), null for Esc (leave it). Given up when asker is gone or hidden.</summary>
        internal static void Capture(Behaviour asker, Action<string> onKey)
        {
            s_asker = asker;
            s_onKey = onKey;
            AppDomain.CurrentDomain.SetData(CapturingSlot, int.MaxValue);
            GameKeys?.Disable();
        }

        // Esc while a key is being chosen only ends that: without this the game would open its pause menu as well.
        // Never taken out again: the game removes the newest handler, which could be another mod's. Left in, it does nothing.
        private void Awake() => GameInput.RegisterEscapeHandler(GameInput.EscapeHandler.Transient, () => Capturing);

        private void Update()
        {
            var keyboard = Keyboard.current;
            if (keyboard == null) return;
            if (s_onKey != null && (s_asker == null || !s_asker.isActiveAndEnabled || Typing)) Finish();
            if (s_onKey != null) { ReadKey(keyboard); return; }
            if (Time.unscaledTime >= _nextHostCheck)
            {
                _host = ModSettings.Self != null && ModSettings.Self.IsHost;
                _nextHostCheck = Time.unscaledTime + 1f;
            }
            if (_host && !Capturing && Pressed(keyboard, HostPage.Page.GetText(HostPage.OpenKey)))
                SettingsWindow.Toggle();
            if (!Capturing && !Typing)
                Page.Press(key => Pressed(keyboard, key), (s, e) => ModSettings.Log.Error(e, "The hotkey \"" + s.Label + "\" of " + Page.ModName + " failed"));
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
                Finish();
                onKey(result);
                return;
            }
        }

        // The slot holds the last frame in which a key belongs to the capture: the key just read must not also open the window.
        private static bool Capturing => AppDomain.CurrentDomain.GetData(CapturingSlot) is int last && Time.frameCount <= last;

        private static void Finish()
        {
            s_onKey = null;
            s_asker = null;
            AppDomain.CurrentDomain.SetData(CapturingSlot, Time.frameCount);
            if (!Typing) GameKeys?.Enable(); // while the player types in a box the game keeps them off itself
        }

        // The game's own keys (map, time, throttle...) rest while a key is being chosen.
        private static InputActionMap GameKeys => GameInput.Shared == null ? null : GameInput.Shared.inputActions.FindActionMap("Game");

        private static bool Typing
        {
            get
            {
                var selected = EventSystem.current == null ? null : EventSystem.current.currentSelectedGameObject;
                return selected != null && selected.GetComponent<TMP_InputField>() != null;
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
