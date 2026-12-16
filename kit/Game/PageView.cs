using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using TMPro;
using UI.Builder;
using UnityEngine;

namespace CasperSettings
{
    /// <summary>Draws one mod's page with the game's own controls.</summary>
    internal sealed class PageView
    {
        private const float ControlWidth = 220f;
        private readonly SettingsPage _page;
        private readonly UIState<string> _tab = new UIState<string>(null);
        private readonly Dictionary<SettingsHeading, UIState<bool>> _open = new Dictionary<SettingsHeading, UIState<bool>>();

        public PageView(SettingsPage page) { _page = page; }

        /// <summary>The full page: title, tabs, settings. Takes a boxed UIPanelBuilder, see Copy.</summary>
        public void Draw(object builder)
        {
            var b = (UIPanelBuilder)builder;
            b.HStack(h =>
            {
                h.VStack(v => v.AddTitle(_page.ModName, "by " + _page.Author + (_page.Version.Length > 0 ? "  |  version " + _page.Version : ""))).FlexibleWidth();
                h.AddButtonCompact("Reset all", () => { _page.ResetAll(); b.Rebuild(); }).Tooltip("Reset all", "Puts every setting of this mod back to how it came.");
            });
            if (_page.Tabs.Count == 1) b.VScrollView(v => DrawTab(v, _page.Tabs[0]));
            else b.AddTabbedPanels(_tab, t =>
            {
                foreach (var tab in _page.Tabs) t.AddTab(tab.Title, tab.Title, p => p.VScrollView(v => DrawTab(v, tab)));
            });
            b.AddLabel("<size=80%><color=#999999>Changes are saved as you make them.</color></size>");
        }

        /// <summary>The same settings without tabs or a scroll view, for screens that bring their own.</summary>
        public void DrawFlat(object builder)
        {
            foreach (var tab in _page.Tabs) DrawTab((UIPanelBuilder)builder, tab);
        }

        private void DrawTab(UIPanelBuilder b, SettingsTab tab)
        {
            foreach (var heading in tab.Headings)
            {
                if (!_open.TryGetValue(heading, out var open)) _open[heading] = open = new UIState<bool>(heading.StartsOpen);
                b.AddExpandable(heading.Title, open, x => { foreach (var s in heading.Settings) x.AddRebuildableSection(row => DrawRow(row, s)); }, ExpandableStyle.SectionHeader);
            }
        }

        private void DrawRow(UIPanelBuilder row, Setting s)
        {
            row.HStack(h =>
            {
                h.VStack(v =>
                {
                    v.AddLabel(s.Label + (s.TagText == null ? "" : "  <size=75%><color=#D9A441>" + s.TagText + "</color></size>"));
                    var help = s.Help + (s.Reload ? " <color=#E79B6A>Takes effect after the map reloads.</color>" : "");
                    if (help.Length > 0) v.AddLabel("<size=80%><color=#A89E89>" + help + "</color></size>");
                }).FlexibleWidth();
                if (_page.IsChanged(s.Id))
                    h.AddButtonCompact("Reset", () => { _page.Reset(s.Id); row.SetNeedsRebuild(); }).Tooltip("Changed", "Click to put this setting back to how it came.");
                DrawControl(h, row, s);
            });
            row.AddHRule();
        }

        private void DrawControl(UIPanelBuilder h, UIPanelBuilder row, Setting s)
        {
            void Set(object value) { _page.Set(s.Id, value); row.SetNeedsRebuild(); }
            switch (s.Kind)
            {
                case SettingKind.Toggle:
                    h.AddToggle(() => _page.GetBool(s.Id), on => Set(on));
                    break;
                case SettingKind.Slider:
                    // While dragging only the number shown moves; the value is stored when the player lets go.
                    float? dragged = null;
                    float Shown() => dragged ?? _page.GetNumber(s.Id);
                    h.AddSlider(Shown, () => Number(Shown()) + (string.IsNullOrEmpty(s.Unit) ? "" : " " + s.Unit),
                        v => dragged = (float)s.Accept(v), s.Min, s.Max, false, _ => { if (dragged.HasValue) Set(dragged.Value); }).Width(ControlWidth);
                    break;
                case SettingKind.Number:
                    h.AddInputField(Number(_page.GetNumber(s.Id)), text =>
                        Set(float.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var n) ? (object)n : null),
                        Number(s.Min) + " to " + Number(s.Max)).Width(ControlWidth);
                    break;
                case SettingKind.Text:
                    h.AddInputField(_page.GetText(s.Id), text => Set(text)).Width(ControlWidth);
                    break;
                case SettingKind.Choice:
                    var choices = s.Choices.ToList();
                    h.AddDropdown(choices, choices.IndexOf(_page.GetText(s.Id)), i => Set(choices[i])).Width(ControlWidth);
                    break;
                case SettingKind.Hotkey:
                    var key = _page.GetText(s.Id);
                    TMP_Text label = null;
                    h.AddButton(key.Length > 0 ? key : "No key", () => { label.text = "Press a key"; KeyWatcher.Capture(label, pressed => Set(pressed)); }, text => label = text)
                        .Tooltip("Change the key", "Click, then press the keys you want. Esc leaves it as it is, Backspace clears it.").Width(ControlWidth);
                    break;
            }
        }

        private static string Number(float n) => n.ToString("0.###", CultureInfo.InvariantCulture);
    }
}
