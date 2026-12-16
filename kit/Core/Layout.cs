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

    internal sealed class SettingsHeading : SettingsList
    {
        public readonly string Title;
        public readonly bool StartsOpen;
        internal SettingsHeading(SettingsPage page, string title, bool startsOpen) : base(page, "") { Title = title; StartsOpen = startsOpen; }
    }

    /// <summary>Everything a modder can put on a page. Used for headings, and for one row of a table or one name of a pick.</summary>
    internal class SettingsList
    {
        private readonly SettingsPage _page;
        private readonly string _prefix;
        public readonly List<Setting> Items = new List<Setting>();

        internal SettingsList(SettingsPage page, string prefix) { _page = page; _prefix = prefix; }

        // ----- settings the player changes; read them with the page's GetBool, GetNumber, GetText, GetList

        public Setting Toggle(string id, string label, bool def, string help) =>
            Add(id, label, help, SettingKind.Toggle, def);

        public Setting Slider(string id, string label, float min, float max, float def, float step, string help, string unit = "") =>
            Add(id, label, help, SettingKind.Slider, def, s => { s.Min = min; s.Max = max; s.Step = step; s.Unit = unit; });

        public Setting Number(string id, string label, float min, float max, float def, string help, string unit = "") =>
            Add(id, label, help, SettingKind.Number, def, s => { s.Min = min; s.Max = max; s.Unit = unit; });

        public Setting Text(string id, string label, string def, string help) =>
            Add(id, label, help, SettingKind.Text, def);

        /// <summary>A text box of several lines.</summary>
        public Setting BigText(string id, string label, string def, string help, int lines = 4) =>
            Add(id, label, help, SettingKind.Text, def, s => s.Lines = Math.Max(2, lines));

        /// <summary>A dropdown.</summary>
        public Setting Choice(string id, string label, IReadOnlyList<string> choices, string def, string help) =>
            Add(id, label, help, SettingKind.Choice, def, s => s.ChoiceList = () => choices);

        /// <summary>A dropdown whose list is asked for each time, for example the tracks of the loaded map.</summary>
        public Setting Choice(string id, string label, Func<IReadOnlyList<string>> choices, string def, string help) =>
            Add(id, label, help, SettingKind.Choice, def, s => { s.ChoiceList = choices; s.OpenChoices = true; });

        /// <summary>A few choices side by side, one click each.</summary>
        public Setting ButtonRow(string id, string label, IReadOnlyList<string> choices, string def, string help) =>
            Add(id, label, help, SettingKind.Choice, def, s => { s.ChoiceList = () => choices; s.AsButtons = true; });

        /// <summary>Tick as many as you like.</summary>
        public Setting Checklist(string id, string label, IReadOnlyList<string> choices, IReadOnlyList<string> def, string help) =>
            Add(id, label, help, SettingKind.Checklist, def, s => s.ChoiceList = () => choices);

        public Setting Checklist(string id, string label, Func<IReadOnlyList<string>> choices, string help) =>
            Add(id, label, help, SettingKind.Checklist, "", s => { s.ChoiceList = choices; s.OpenChoices = true; });

        /// <summary>A color as text, "#RRGGBB".</summary>
        public Setting Color(string id, string label, string def, string help) =>
            Add(id, label, help, SettingKind.Color, def);

        public Setting Hotkey(string id, string label, string def, string help) =>
            Add(id, label, help, SettingKind.Hotkey, def);

        // ----- things to click and look at

        /// <summary>Runs your own code.</summary>
        public Setting Button(string label, string buttonText, Action onClick, string help = "") =>
            Put(new Setting { Kind = SettingKind.Button, Label = label, Unit = buttonText, Help = help, Click = onClick });

        /// <summary>Plain words. A link is written as &lt;link="https://..."&gt;text&lt;/link&gt;.</summary>
        public Setting Note(string text) => Put(new Setting { Kind = SettingKind.Note, Label = text });

        public Setting Warning(string text) => Put(new Setting { Kind = SettingKind.Note, Label = text, IsWarning = true });

        /// <summary>A line that keeps itself up to date.</summary>
        public Setting Live(string label, Func<string> text, string help = "") =>
            Put(new Setting { Kind = SettingKind.Live, Label = label, Help = help, LiveText = text });

        /// <summary>A bar that keeps itself up to date, from 0 to 1.</summary>
        public Setting Progress(string label, Func<float> amount, string help = "") =>
            Put(new Setting { Kind = SettingKind.Progress, Label = label, Help = help, Amount = amount });

        /// <summary>A .png or .jpg from your mod's folder.</summary>
        public Setting Picture(string file, float height) =>
            Put(new Setting { Kind = SettingKind.Picture, Unit = file, Max = height });

        // ----- settings for each name in a list

        /// <summary>One row for each name. What you add for a row are its columns. Id of a cell: SettingsPage.Id("tracks", "Track 1", "use").</summary>
        public Setting Table(string id, string label, Func<IEnumerable<string>> names, Action<SettingsList, string> row, string help = "") =>
            Add(id, label, help, SettingKind.Table, null, s => { s.Describe = row; s.From(names); });

        /// <summary>A dropdown that changes what is below it: every name has settings of its own, and can hold tables and further picks.</summary>
        public Setting Pick(string id, string label, Func<IEnumerable<string>> names, Action<SettingsList, string> section, string help = "") =>
            Add(id, label, help, SettingKind.Pick, null, s => { s.Describe = section; s.From(names); });

        private Setting Add(string id, string label, string help, SettingKind kind, object def, Action<Setting> more = null)
        {
            var s = new Setting { Label = label ?? "", Help = help ?? "", Kind = kind, Default = def };
            more?.Invoke(s);
            _page.Register(s, _prefix, id);
            return Put(s);
        }

        internal Setting Put(Setting s)
        {
            s.Page = _page;
            Items.Add(s);
            return s;
        }
    }
}
