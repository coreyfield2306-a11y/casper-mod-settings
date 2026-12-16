using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace CasperSettings
{
    internal enum SettingKind
    {
        // hold a value
        Toggle, Slider, Number, Text, Choice, Checklist, Color, Hotkey,
        // hold none
        Button, Note, Live, Progress, Picture, Custom,
        // hold settings of their own, one set for each name in a list
        Table, Pick,
    }

    /// <summary>One thing on a mod's page as the modder described it. Id is stored in the player's file: never change it.</summary>
    internal sealed class Setting
    {
        public string Id, Label = "", Help = "", Unit, TagText;
        public SettingKind Kind;
        public object Default;
        public float Min, Max, Step;
        public Func<IReadOnlyList<string>> ChoiceList;
        public bool OpenChoices;   // the list comes from the game and may change: any text is kept
        public bool AsButtons, IsWarning;
        public int Lines = 1;
        public bool Reload, WithRailroad, HostRule;
        public Action Click;
        public Func<string> LiveText;
        public Func<float> Amount;
        public Action<object> Draw;
        public Action<SettingsList, string> Describe;
        public string Chosen;

        private Func<bool> _showIf, _enableIf;
        private Func<IEnumerable<string>> _names;
        private readonly Dictionary<string, SettingsList> _sections = new Dictionary<string, SettingsList>();
        internal SettingsPage Page;

        /// <summary>A word of your own beside the label, such as NEW.</summary>
        public Setting Tag(string text) { TagText = text; return this; }
        /// <summary>Tells the player that the change works after the map reloads.</summary>
        public Setting NeedsReload() { Reload = true; return this; }
        /// <summary>Hidden while this is false.</summary>
        public Setting ShowIf(Func<bool> rule) { _showIf = rule; return this; }
        /// <summary>Grayed out while this is false.</summary>
        public Setting EnableIf(Func<bool> rule) { _enableIf = rule; return this; }
        /// <summary>Hotkeys: runs your own code when the player presses the key. Not while they type, and not while this is grayed out.</summary>
        public Setting OnPress(Action action) { Click = action; return this; }
        /// <summary>Saved in the railroad's own save instead of for the whole game. In multiplayer everybody has the host's value.</summary>
        public Setting PerRailroad() { WithRailroad = true; return this; }
        /// <summary>In multiplayer everybody has the host's value and only the host can change it.</summary>
        public Setting HostOnly() { HostRule = true; return this; }

        public bool HasValue => Kind <= SettingKind.Hotkey;
        public bool HasSections => Kind == SettingKind.Table || Kind == SettingKind.Pick;
        public bool Visible => Ask(_showIf);
        internal bool Enabled => Ask(_enableIf);

        // A rule that fails must not take a setting away from the player.
        private static bool Ask(Func<bool> rule)
        {
            try { return rule == null || rule(); }
            catch (Exception) { return true; }
        }

        internal Setting From(Func<IEnumerable<string>> names) { _names = names; return this; }

        /// <summary>The choices right now. A list that fails is an empty one, for example when no map is loaded yet.</summary>
        public IReadOnlyList<string> Choices()
        {
            try { return ChoiceList() ?? new string[0]; }
            catch (Exception) { return new string[0]; }
        }

        /// <summary>Tables and picks: the names in the list right now.</summary>
        public List<string> Names()
        {
            try { return (_names() ?? new string[0]).Where(n => !string.IsNullOrEmpty(n)).Distinct().ToList(); }
            catch (Exception) { return new List<string>(); } // for example no map loaded yet
        }

        /// <summary>Picks: the name whose settings are shown.</summary>
        public string Shown
        {
            get
            {
                var names = Names();
                return names.Contains(Chosen) ? Chosen : names.FirstOrDefault();
            }
        }

        /// <summary>The settings of one name. Described when first asked for, then kept.</summary>
        public SettingsList Section(string name)
        {
            var safe = SettingsPage.Safe(name);
            if (_sections.TryGetValue(safe, out var found)) return found;
            var real = Names().Find(n => SettingsPage.Safe(n) == safe) ?? name;
            _sections[safe] = found = new SettingsList(Page, Id + "/" + safe + "/");
            Describe(found, real);
            return found;
        }

        internal IEnumerable<SettingsList> KnownSections => _sections.Values;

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
                    return value is string c && (OpenChoices || Choices().Contains(c)) ? c : null;
                case SettingKind.Checklist: // kept as one text, a line for each ticked name
                    var ticked = value is string lines ? lines.Split('\n') : value as IEnumerable<string>;
                    if (ticked == null) return null;
                    return string.Join("\n", OpenChoices ? ticked.Where(t => t.Length > 0).Distinct() : Choices().Where(ticked.Contains));
                case SettingKind.Color:
                    var hex = (value as string)?.TrimStart('#');
                    return hex != null && (hex.Length == 6 || hex.Length == 8)
                        && uint.TryParse(hex, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out _) ? "#" + hex.ToUpperInvariant() : null;
                case SettingKind.Hotkey:
                    if (!(value is string h)) return null;
                    if (h.Length == 0) return h; // no key bound
                    return Hotkey.TryParse(h, out var key) ? key.ToString() : null;
                default:
                    return value as string;
            }
        }
    }
}
