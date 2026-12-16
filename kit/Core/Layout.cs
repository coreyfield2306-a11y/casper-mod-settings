using System;
using System.Collections.Generic;

namespace CasperSettings
{
    /// <summary>A tab of a mod's page. Tabs, headings and settings show in the order they were added.</summary>
    internal sealed class SettingsTab
    {
        private readonly SettingsPage _page;
        public readonly string Title;
        public readonly List<SettingsHeading> Headings = new List<SettingsHeading>();

        internal SettingsTab(SettingsPage page, string title) { _page = page; Title = title; }

        public SettingsHeading Heading(string title, bool startsOpen = true)
        {
            var found = Headings.Find(h => h.Title == title);
            if (found == null) Headings.Add(found = new SettingsHeading(_page, title, startsOpen));
            return found;
        }
    }

    internal sealed class SettingsHeading
    {
        private readonly SettingsPage _page;
        public readonly string Title;
        public readonly bool StartsOpen;
        public readonly List<Setting> Settings = new List<Setting>();

        internal SettingsHeading(SettingsPage page, string title, bool startsOpen) { _page = page; Title = title; StartsOpen = startsOpen; }

        public Setting Toggle(string id, string label, bool def, string help) =>
            Add(new Setting { Id = id, Label = label, Help = help, Kind = SettingKind.Toggle, Default = def });

        public Setting Slider(string id, string label, float min, float max, float def, float step, string help, string unit = "") =>
            Add(new Setting { Id = id, Label = label, Help = help, Unit = unit, Kind = SettingKind.Slider, Min = min, Max = max, Step = step, Default = def });

        public Setting Number(string id, string label, float min, float max, float def, string help, string unit = "") =>
            Add(new Setting { Id = id, Label = label, Help = help, Unit = unit, Kind = SettingKind.Number, Min = min, Max = max, Default = def });

        public Setting Text(string id, string label, string def, string help) =>
            Add(new Setting { Id = id, Label = label, Help = help, Kind = SettingKind.Text, Default = def });

        public Setting Choice(string id, string label, IReadOnlyList<string> choices, string def, string help) =>
            Add(new Setting { Id = id, Label = label, Help = help, Kind = SettingKind.Choice, Choices = choices, Default = def });

        public Setting Hotkey(string id, string label, string def, string help) =>
            Add(new Setting { Id = id, Label = label, Help = help, Kind = SettingKind.Hotkey, Default = def });

        private Setting Add(Setting s)
        {
            _page.Register(s);
            Settings.Add(s);
            return s;
        }
    }
}
