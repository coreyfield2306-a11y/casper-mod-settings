using System;
using System.Collections.Generic;

namespace CasperSettings
{
    internal enum SettingKind { Toggle, Slider, Number, Text, Choice, Hotkey }

    /// <summary>One setting as the modder described it. Id is stored in the player's file: never change it.</summary>
    internal sealed class Setting
    {
        public string Id, Label, Help, Unit, TagText;
        public SettingKind Kind;
        public object Default;
        public float Min, Max, Step;
        public IReadOnlyList<string> Choices;
        public bool Reload;

        public Setting Tag(string text) { TagText = text; return this; }
        public Setting NeedsReload() { Reload = true; return this; }

        /// <summary>The value as this setting can hold it, or null when it cannot.</summary>
        internal object Accept(object value)
        {
            switch (Kind)
            {
                case SettingKind.Toggle:
                    return value is bool ? value : null;
                case SettingKind.Slider:
                case SettingKind.Number:
                    if (!(value is float || value is double || value is int || value is long)) return null;
                    double n = Convert.ToDouble(value);
                    if (double.IsNaN(n) || double.IsInfinity(n)) return null;
                    if (Step > 0) n = Min + Math.Round((n - Min) / Step) * Step;
                    return (float)Math.Max(Min, Math.Min(Max, n));
                case SettingKind.Choice:
                    return value is string c && Contains(Choices, c) ? c : null;
                case SettingKind.Hotkey:
                    if (!(value is string h)) return null;
                    if (h.Length == 0) return h; // no key bound
                    return Hotkey.TryParse(h, out var key) ? key.ToString() : null;
                default:
                    return value as string;
            }
        }

        private static bool Contains(IReadOnlyList<string> list, string s)
        {
            foreach (var item in list) if (item == s) return true;
            return false;
        }
    }
}
