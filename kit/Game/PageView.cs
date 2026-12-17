using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using TMPro;
using UI.Builder;
using UnityEngine;
using UnityEngine.UI;

namespace CasperSettings
{
    /// <summary>Draws one mod's page with the game's own controls.</summary>
    internal sealed class PageView
    {
        private const float NameWidth = 120f;
        private readonly bool _narrow;
        private readonly float _controlWidth;
        private readonly SettingsPage _page;
        private readonly UIState<string> _tab = new UIState<string>(null);
        private readonly Dictionary<SettingsHeading, UIState<bool>> _open = new Dictionary<SettingsHeading, UIState<bool>>();
        private readonly Dictionary<string, Texture2D> _pictures = new Dictionary<string, Texture2D>();

        /// <summary>narrow: the first guess for the Preferences window and the mod list. After that every row goes by the room it really has.</summary>
        public PageView(SettingsPage page, bool narrow = false) { _page = page; _narrow = narrow; _controlWidth = 220f; }

        /// <summary>The full page: title, tabs, settings. Takes a boxed UIPanelBuilder, see Copy.</summary>
        public void Draw(object builder)
        {
            var b = (UIPanelBuilder)builder;
            var head = b.HStack(h =>
            {
                Rest(h.VStack(v => v.AddTitle(_page.ModName, "by " + _page.Author + (_page.Version.Length > 0 ? "  |  version " + _page.Version : ""))));
                h.AddButtonCompact("Reset all", () => { _page.ResetAll(); b.Rebuild(); }).Tooltip("Reset all", "Puts every setting of this mod back to how it came.");
            });
            Level(head);
            // Measured on what holds the page: it is still there, with its width, after the page is drawn again.
            var holder = (RectTransform)head.parent;
            bool TabsFit() => holder.rect.width < 1f || holder.rect.width >= _page.Tabs.Sum(t => 7.4f * t.Title.Length + 8f);
            var fit = TabsFit();
            RowWatcher.On(head.gameObject, () => TabsFit() ? ">" : "<", b.SetNeedsRebuild);
            if (_page.Tabs.Count == 1) b.VScrollView(v => DrawTab(v, _page.Tabs[0]));
            else if (!fit) // more tabs than the window is wide: a dropdown holds them all
            {
                var titles = _page.Tabs.Select(t => t.Title).ToList();
                int shown = Math.Max(0, titles.IndexOf(_tab.Value));
                b.AddDropdown(titles, shown, i => { _tab.Value = titles[i]; b.SetNeedsRebuild(); });
                b.VScrollView(v => DrawTab(v, _page.Tabs[shown]));
            }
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
                b.AddExpandable(heading.Title, open, x => DrawList(x, heading), ExpandableStyle.SectionHeader);
            }
        }

        private void DrawList(UIPanelBuilder b, SettingsList list)
        {
            foreach (var s in list.Items)
                b.AddRebuildableSection(row =>
                {
                    try { DrawRow(row, s); }
                    catch (Exception e)
                    {
                        ModSettings.Log.Error(e, "Mod Settings: \"" + s.Label + "\" of " + _page.ModName + " could not be drawn");
                        row.AddLabel("This setting could not be shown.");
                    }
                });
        }

        private void DrawRow(UIPanelBuilder row, Setting s)
        {
            // Holds the watcher, also while the row itself is hidden.
            var watch = row.HStack(_ => { });
            var need = Need(s);
            bool Narrow() => IsNarrow(watch, need);
            RowWatcher.On(watch.gameObject, () => State(s) + (Narrow() ? "<" : ">"), row.SetNeedsRebuild);
            if (!s.Visible) return;
            var narrow = Narrow();
            var body = row.VStack(v => DrawBody(v, row, s, narrow));
            if (!CanUse(s)) Gray(body.gameObject);
            row.Spacer(4f);
            // A line between settings. The settings below a picked name end with a line of their own.
            if (s.Kind == SettingKind.Note || s.Kind == SettingKind.Picture || s.Kind == SettingKind.Custom || (s.Kind == SettingKind.Pick && s.Shown != null)) return;
            row.AddHRule();
            row.Spacer(4f);
        }

        private void DrawBody(UIPanelBuilder v, UIPanelBuilder row, Setting s, bool narrow)
        {
            switch (s.Kind)
            {
                case SettingKind.Note:
                    v.AddLabel(s.IsWarning ? "<color=#E79B6A>" + s.Label + "</color>" : s.Label);
                    return;
                case SettingKind.Picture:
                    DrawPicture(v, s);
                    return;
                case SettingKind.Custom:
                    s.Draw(v);
                    return;
                case SettingKind.Table:
                    DrawWords(v, s);
                    DrawTable(v, s, narrow);
                    return;
            }
            // Without the room a wide control goes under its words instead of squeezing them.
            if (narrow) DrawWords(v, s);
            Level(v.HStack(h =>
            {
                if (narrow) h.Spacer(); else Rest(h.VStack(w => DrawWords(w, s)));
                if (s.HasValue && _page.IsChanged(s.Id) && _page.CanChange(s))
                    h.AddButtonCompact("Reset", () => { _page.Reset(s.Id); row.SetNeedsRebuild(); }).Tooltip("Changed", "Click to put this setting back to how it came.");
                if (s.Lines == 1 && s.Kind != SettingKind.Checklist) DrawControl(h, row, s, _controlWidth);
            }));
            if (s.Lines > 1)
                v.AddMultilineTextEditor(_page.GetText(s.Id), "", _ => { }, text => Set(row, s, text)).Height(s.Lines * 20f + 12f);
            if (s.Kind == SettingKind.Checklist)
            {
                var ticked = _page.GetList(s.Id);
                foreach (var name in s.Choices())
                    v.HStack(h =>
                    {
                        h.Spacer(12f);
                        h.AddToggle(() => ticked.Contains(name), on => { _page.SetChecked(s.Id, name, on); row.SetNeedsRebuild(); });
                        Rest(h.AddLabel(name));
                    });
            }
            if (s.Kind == SettingKind.Pick && s.Shown != null)
            {
                v.Spacer(6f);
                v.HStack(h => { h.Spacer(16f); Rest(h.VStack(inner => DrawList(inner, s.Section(s.Shown)))); });
            }
        }

        private void DrawWords(UIPanelBuilder v, Setting s)
        {
            v.AddLabel(Name(s) + (s.TagText == null ? "" : "  <size=75%><color=#D9A441>" + s.TagText + "</color></size>"));
            var help = s.Help + (s.Reload ? " <color=#E79B6A>Takes effect after the map reloads.</color>" : "");
            var why = s.HasValue ? _page.WhyNot(s) : "";
            if (why.Length > 0) help += " <color=#E79B6A>" + why + "</color>";
            if (help.Length > 0) v.AddLabel("<size=80%><color=#A89E89>" + help.Trim() + "</color></size>");
        }

        private void DrawControl(UIPanelBuilder h, UIPanelBuilder row, Setting s, float width)
        {
            switch (s.Kind)
            {
                case SettingKind.Toggle:
                    h.AddToggle(() => _page.GetBool(s.Id), on => Set(row, s, on));
                    break;
                case SettingKind.Slider:
                    // While dragging only the number shown moves; the value is stored when the player lets go.
                    float? dragged = null;
                    float Shown() => dragged ?? _page.GetNumber(s.Id);
                    KeepKnobInside(h.AddSlider(Shown, () => Number(Shown()) + (string.IsNullOrEmpty(s.Unit) || LongUnit(s) ? "" : " " + s.Unit),
                        v => dragged = (float)s.Accept(v), s.Min, s.Max, false, _ => { if (dragged.HasValue) Set(row, s, dragged.Value); }).Width(width));
                    break;
                case SettingKind.Number:
                    Box(h.AddInputField(Number(_page.GetNumber(s.Id)), text =>
                        Set(row, s, float.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var n) ? (object)n : null),
                        Number(s.Min) + " to " + Number(s.Max)), width)
                        .Tooltip(s.Label, Number(s.Min) + " to " + Number(s.Max) + (string.IsNullOrEmpty(s.Unit) ? "" : " " + s.Unit));
                    break;
                case SettingKind.Text:
                    Box(h.AddInputField(_page.GetText(s.Id), text => Set(row, s, text)), width);
                    break;
                case SettingKind.Choice:
                    var now = _page.GetText(s.Id);
                    var choices = s.Choices().ToList();
                    if (!choices.Contains(now)) choices.Insert(0, now); // for example a track that is gone
                    if (s.AsButtons && choices.Sum(ButtonWidth) <= Room(width)) // longer ones do not fit in one row
                        h.AddSegmentedControlCompact(c => { foreach (var name in choices) c.AddSegment(name, name == now, () => Set(row, s, name)); });
                    else h.AddDropdown(choices, choices.IndexOf(now), i => Set(row, s, choices[i])).Width(width);
                    break;
                case SettingKind.Color:
                    // Stored when the picker closes: drawing the row again would shut it. No color then means its Default button was
                    // pressed or the code box was emptied: the setting goes back to its own starting color.
                    h.AddColorDropdown(_page.GetText(s.Id), () => { }, _ => { }, hex => Set(row, s, hex ?? s.Default)).Width(width);
                    break;
                case SettingKind.Hotkey:
                    var key = _page.GetText(s.Id);
                    TMP_Text label = null;
                    h.AddButton(key.Length > 0 ? key : "No key", () => { label.text = "Press a key"; KeyWatcher.Capture(label, pressed => Set(row, s, pressed)); }, text => label = text)
                        .Tooltip("Change the key", "Click, then press the keys you want. Esc leaves it as it is, Backspace clears it.").Width(width);
                    break;
                case SettingKind.Button:
                    var button = h.AddButtonCompact(s.Unit, () =>
                    {
                        try { s.Click(); }
                        catch (Exception e) { ModSettings.Log.Error(e, "The button \"" + s.Unit + "\" of " + _page.ModName + " failed"); }
                        row.SetNeedsRebuild();
                    });
                    if (ButtonWidth(s.Unit) > Room(width)) button.Tooltip(s.Unit, s.Help).Width(Room(width));
                    break;
                case SettingKind.Live:
                    h.AddLabel(Live(s)).Width(width);
                    break;
                case SettingKind.Progress:
                    h.AddProgressBar(Amount(s)).Width(width);
                    break;
                case SettingKind.Pick:
                    var names = s.Names();
                    if (names.Count == 0) h.AddLabel("Nothing to choose yet").Width(width);
                    else h.AddDropdown(names, names.IndexOf(s.Shown), i => { s.Chosen = names[i]; row.SetNeedsRebuild(); }).Width(width);
                    break;
                case SettingKind.Note:
                    h.AddLabel(s.Label).Width(width);
                    break;
            }
        }

        private void DrawTable(UIPanelBuilder v, Setting table, bool narrow)
        {
            var names = table.Names();
            if (names.Count == 0) { v.AddLabel("<color=#999999>Nothing here yet.</color>"); return; }
            if (narrow) // columns do not fit: every row becomes a small list
            {
                foreach (var name in names)
                {
                    v.AddLabel("<b>" + name + "</b>");
                    v.HStack(h => { h.Spacer(16f); Rest(h.VStack(inner => DrawList(inner, table.Section(name)))); });
                }
                return;
            }
            v.HStack(h =>
            {
                Rest(h.AddLabel(""));
                foreach (var column in table.Section(names[0]).Items)
                {
                    var head = h.AddLabel("<size=80%><color=#A89E89>" + Name(column) + "</color></size>").Width(Column(column));
                    if (column.Help.Length > 0) head.Tooltip(column.Label, column.Help);
                }
            });
            foreach (var name in names)
                v.AddRebuildableSection(row =>
                {
                    var cells = table.Section(name).Items;
                    var line = row.HStack(h =>
                    {
                        Rest(h.AddLabel(name));
                        foreach (var cell in cells)
                        {
                            var box = h.HStack(c => { if (cell.Visible) DrawControl(c, row, cell, Column(cell)); }).Width(Column(cell));
                            Level(box);
                            if (!CanUse(cell)) Gray(box.gameObject);
                        }
                    }); Level(line);
                    RowWatcher.On(line.gameObject, () => string.Join("|", cells.Select(State)), row.SetNeedsRebuild);
                });
        }

        private static float Column(Setting s)
        {
            switch (s.Kind)
            {
                case SettingKind.Toggle: return 60f;
                case SettingKind.Number: return 70f;
                case SettingKind.Button: return Mathf.Clamp(ButtonWidth(s.Unit), 90f, 150f);
                case SettingKind.Slider: case SettingKind.Choice: return 150f;
                default: return 110f;
            }
        }

        private void DrawPicture(UIPanelBuilder v, Setting s)
        {
            if (!_pictures.TryGetValue(s.Unit, out var picture) || picture == null)
            {
                picture = new Texture2D(2, 2);
                try { picture.LoadImage(File.ReadAllBytes(Path.Combine(_page.Folder, s.Unit))); }
                catch (IOException) { v.AddLabel("<color=#999999>Picture not found: " + s.Unit + "</color>"); return; }
                _pictures[s.Unit] = picture;
            }
            v.AddLabel("", text =>
            {
                var image = new GameObject("Picture", typeof(RectTransform), typeof(RawImage));
                image.transform.SetParent(text.transform, false);
                image.GetComponent<RawImage>().texture = picture;
                var r = (RectTransform)image.transform;
                r.anchorMin = Vector2.zero; r.anchorMax = new Vector2(0f, 1f); r.pivot = new Vector2(0f, 0.5f);
                r.anchoredPosition = Vector2.zero; r.sizeDelta = new Vector2(s.Max * picture.width / picture.height, 0f);
            }).Height(s.Max);
        }

        private void Set(UIPanelBuilder row, Setting s, object value) { _page.Set(s.Id, value); row.SetNeedsRebuild(); }

        private bool CanUse(Setting s) => s.HasValue ? _page.CanChange(s) : s.Enabled;

        // Everything a row shows that can change without a click in it.
        private string State(Setting s)
        {
            if (!s.Visible) return "hidden";
            var what = CanUse(s) ? "" : "gray";
            if (s.HasValue) what += _page.WhyNot(s) + _page.Get(s.Id) + (s.OpenChoices ? string.Join("\n", s.Choices()) : "");
            if (s.HasSections) what += string.Join("\n", s.Names()) + "|" + s.Chosen;
            if (s.Kind == SettingKind.Live) what += Live(s);
            if (s.Kind == SettingKind.Progress) what += Amount(s).ToString("0.00");
            return what;
        }

        private static string Live(Setting s)
        {
            try { return s.LiveText() ?? ""; }
            catch (Exception) { return "-"; } // for example no map loaded yet
        }

        private static float Amount(Setting s)
        {
            try { var n = s.Amount(); return n > 0f ? Math.Min(n, 1f) : 0f; } // also when it is no number
            catch (Exception) { return 0f; }
        }

        // The width a row needs to be drawn side by side. 0: it always fits.
        private static float Need(Setting s)
        {
            if (s.Kind == SettingKind.Table)
            {
                var names = s.Names();
                return names.Count == 0 ? 0f : NameWidth + s.Section(names[0]).Items.Sum(c => Column(c) + 4f);
            }
            if (s.Kind == SettingKind.Button && ButtonWidth(s.Unit) > 160f) return 500f;
            var small = !s.HasValue && s.Kind != SettingKind.Pick && s.Kind != SettingKind.Live && s.Kind != SettingKind.Progress;
            return small || s.Kind == SettingKind.Toggle || s.Kind == SettingKind.Checklist || s.Lines > 1 ? 0f : 500f;
        }

        // The player can resize every window the settings are in. Before the first layout there is no width yet: then the usual one for that window.
        // Measured from the row to the right edge of the visible page: a row that holds a wide table is itself as wide as the table.
        private bool IsNarrow(RectTransform line, float need)
        {
            if (need <= 0f) return false;
            var page = line.GetComponentInParent<ScrollRect>();
            if (page == null || page.viewport == null || page.viewport.rect.width < 1f) return _narrow;
            var view = page.viewport;
            return view.rect.xMax - view.InverseTransformPoint(line.position).x - line.rect.xMin < need;
        }

        // Words get the room the controls leave and wrap in it. Without a preferred width of their own a long line asks for all of it, and the buttons shrink.
        private static void Rest(RectTransform words) => words.EqualFlexibleWidth(NameWidth).FlexibleWidth().GetComponent<LayoutElement>().minWidth = NameWidth;

        // A text box asks for the width of its whole text; ours goes first, so a long folder name does not push the words aside.
        private static RectTransform Box(RectTransform box, float width) { box.Width(width).GetComponent<LayoutElement>().layoutPriority = 2; return box; }

        // The game's knob reaches past the ends of its track, over the scroll bar or the Reset button.
        private static void KeepKnobInside(RectTransform slider)
        {
            var way = (RectTransform)slider.GetComponent<Slider>().handleRect.parent;
            way.offsetMin += new Vector2(6f, 0f);
            way.offsetMax -= new Vector2(6f, 0f);
            // Long words such as "100 mph" touched the edge of the knob: the game then picks a smaller letter.
            foreach (var words in way.GetComponentsInChildren<TMP_Text>(true)) words.margin += new Vector4(3f, 0f, 3f, 0f);
        }

        // Controls keep their own height and sit in the middle of a tall row.
        private static void Level(RectTransform line)
        {
            var group = line.GetComponent<HorizontalLayoutGroup>();
            group.childForceExpandHeight = false; group.childAlignment = TextAnchor.MiddleLeft;
        }

        private static void Gray(GameObject o)
        {
            var group = o.AddComponent<CanvasGroup>();
            group.alpha = 0.45f; group.interactable = false; group.blocksRaycasts = false;
        }

        // A little more than the game's own button takes for these words.
        private static float ButtonWidth(string words) => 8.6f * (words ?? "").Length + 20f;

        // What a row of buttons may take beside the Reset button, also in the smallest window. A column has only its own width.
        private static float Room(float width) => width < 220f ? width : 280f;

        // The knob of a slider has room for "45 mph" in the game's smallest letters. A longer unit goes behind the name instead.
        private static bool LongUnit(Setting s) => s.Kind == SettingKind.Slider && !string.IsNullOrEmpty(s.Unit)
            && new[] { s.Min, s.Min + s.Step, s.Max - s.Step, s.Max }.Max(n => Letters(Number(n) + " " + s.Unit)) > 6f;

        private static float Letters(string words) => words.Sum(c => " .,-'ijlt/".IndexOf(c) >= 0 ? 0.5f : "mwMW".IndexOf(c) >= 0 ? 1.5f : 1f);

        private static string Name(Setting s) => LongUnit(s) ? s.Label + " (" + s.Unit + ")" : s.Label;

        private static string Number(float n) => n.ToString("0.###", CultureInfo.InvariantCulture);
    }
}
