using System;

namespace CasperSettings
{
    /// <summary>A key with its modifiers, written "Ctrl+Shift+F11". Key is a Unity Input System key name.</summary>
    internal struct Hotkey
    {
        public bool Ctrl, Shift, Alt;
        public string Key;

        public static bool TryParse(string text, out Hotkey hotkey)
        {
            hotkey = default;
            if (string.IsNullOrEmpty(text)) return false;
            var parts = text.Split('+');
            for (int i = 0; i < parts.Length - 1; i++)
            {
                switch (parts[i].Trim().ToLowerInvariant())
                {
                    case "ctrl": hotkey.Ctrl = true; break;
                    case "shift": hotkey.Shift = true; break;
                    case "alt": hotkey.Alt = true; break;
                    default: return false;
                }
            }
            var key = parts[parts.Length - 1].Trim();
            if (key.Length == 0) return false;
            hotkey.Key = char.ToUpperInvariant(key[0]) + key.Substring(1);
            return true;
        }

        public override string ToString() => (Ctrl ? "Ctrl+" : "") + (Shift ? "Shift+" : "") + (Alt ? "Alt+" : "") + Key;
    }
}
