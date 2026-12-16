using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using CasperSettings;

/// <summary>Every kind of item beyond the simple ones, and the rules an item can carry.</summary>
static class Options
{
    sealed class FakeRailroad : IRailroad
    {
        public bool Open { get; set; } = true;
        public bool Host { get; set; } = true;
        public readonly Dictionary<string, object> Values = new Dictionary<string, object>();
        public IEnumerable<string> Ids => Values.Keys.ToList();
        public bool TryGet(string id, out object value) => Values.TryGetValue(id, out value);
        public void Put(string id, object value) => Values[id] = value;
    }

    static SettingsPage New(string file) => new SettingsPage("test.mod", "Test Mod", "Tester", "1.0.0", file);

    public static void Run(Action<string, bool> Check, Func<string> Temp)
    {
        // checklist, colour, button row, big text
        var file = Temp();
        SettingsPage Simple()
        {
            var page = New(file);
            var h = page.Tab("General").Heading("All");
            h.Checklist("cars", "Cars", new[] { "Box", "Tank", "Flat" }, new[] { "Tank" }, "help");
            h.Color("paint", "Paint", "#ff8800", "help");
            h.ButtonRow("side", "Side", new[] { "Left", "Right" }, "Left", "help");
            h.BigText("orders", "Orders", "one\ntwo", "help", 5);
            return page;
        }
        var p = Simple();
        Check("checklist default", p.GetList("cars").SequenceEqual(new[] { "Tank" }));
        p.Set("cars", new[] { "Flat", "Box", "Nonsense" });
        Check("checklist keeps list order, drops unknown", p.GetList("cars").SequenceEqual(new[] { "Box", "Flat" }));
        p.SetChecked("cars", "Box", false);
        Check("untick one", p.GetList("cars").SequenceEqual(new[] { "Flat" }));
        p.SetChecked("cars", "Flat", false);
        Check("nothing ticked is a value of its own", p.GetList("cars").Count == 0 && p.IsChanged("cars") && Simple().GetList("cars").Count == 0);
        Check("colour is one form", p.GetText("paint") == "#FF8800");
        p.Set("paint", "00ff00"); p.Set("paint", "junk");
        Check("colour without # taken, junk ignored", p.GetText("paint") == "#00FF00");
        p.Set("side", "Right");
        Check("button row is a choice", p.GetText("side") == "Right" && Simple().GetText("side") == "Right");
        Check("big text", p.GetText("orders") == "one\ntwo" && p.Find("orders").Lines == 5);

        // things without a value
        int clicks = 0;
        var q = New(Temp());
        var g = q.Tab("General").Heading("More");
        g.Button("Clear the list", "Clear", () => clicks++, "help");
        g.Note("Plain words"); g.Warning("Careful"); g.Live("Cars", () => "12"); g.Progress("Work", () => 0.5f); g.Picture("logo.png", 80);
        Check("items in order", string.Join(",", g.Items.Select(i => i.Kind)) == "Button,Note,Note,Live,Progress,Picture");
        g.Items[0].Click();
        Check("button runs the modder's code", clicks == 1);
        Check("only real settings are reset or searched as such", q.All.Count == 0 && q.SearchText.Contains("Clear the list"));

        // rules
        var r = New(Temp()); var rh = r.Tab("General").Heading("Rules");
        rh.Toggle("on", "On", false, "");
        var later = rh.Slider("power", "Power", 0, 10, 5, 1, "").EnableIf(() => r.GetBool("on"));
        var hidden = rh.Text("name", "Name", "x", "").ShowIf(() => r.GetBool("on"));
        Check("grayed and hidden", !r.CanChange(later) && !hidden.Visible);
        r.Set("on", true);
        Check("comes alive", r.CanChange(later) && hidden.Visible);
        var bad = rh.Text("boom", "Boom", "x", "").ShowIf(() => throw new InvalidOperationException());
        Check("a rule that fails does not hide the setting", bad.Visible);
        var noList = rh.Choice("track", "Track", () => throw new InvalidOperationException(), "Track 1", "");
        var nullList = rh.Checklist("tracks", "Tracks", () => null, "");
        bool Empty(Setting x) { try { return x.Choices().Count == 0; } catch (Exception) { return false; } }
        Check("a list that fails is an empty list", Empty(noList) && Empty(nullList));
        Check("and the player's choice stays", r.GetText("track") == "Track 1");

        // a dropdown that changes what is below it, with a table inside
        var yards = new List<string> { "Bryson", "Ela" };
        var pickFile = Temp();
        SettingsPage Pick()
        {
            var page = New(pickFile);
            page.Tab("Yards").Heading("Yards").Pick("yard", "Yard", () => yards, (yard, name) =>
            {
                yard.Toggle("use", "Use this yard", name == "Bryson", "");
                yard.Table("tracks", "Tracks", () => new[] { name + " 1", "Run/around" }, (track, t) =>
                {
                    track.Toggle("use", "In use", true, "");
                    track.Number("max", "Most cars", 0, 50, 10, "");
                }, "");
            }, "help");
            return page;
        }
        var y = Pick();
        Check("default can differ for each item", y.GetBool("yard/Bryson/use") && !y.GetBool("yard/Ela/use"));
        Check("table cell read before anything is drawn", y.GetNumber("yard/Ela/tracks/Ela 1/max") == 10);
        y.Set("yard/Ela/tracks/Ela 1/max", 22);
        Check("each row on its own", y.GetNumber("yard/Ela/tracks/Ela 1/max") == 22 && y.GetNumber(SettingsPage.Id("yard", "Bryson", "tracks", "Bryson 1", "max")) == 10);
        var slash = SettingsPage.Id("yard", "Ela", "tracks", "Run/around", "use");
        y.Set(slash, false);
        Check("name with a slash", !y.GetBool(slash));
        var pick = y.Tabs[0].Headings[0].Items[0];
        Check("sections of a pick", pick.Names().SequenceEqual(yards) && pick.Section("Ela").Items.Count == 2);
        pick.Chosen = "Ela"; yards.Remove("Ela");
        Check("chosen item gone: first is shown", pick.Shown == "Bryson");
        yards.Clear();
        Check("empty list", pick.Shown == null);
        yards.AddRange(new[] { "Bryson", "Ela" });
        var y2 = Pick();
        Check("kept after restart", y2.GetNumber("yard/Ela/tracks/Ela 1/max") == 22 && !y2.GetBool(slash));
        y2.ResetAll();
        Check("reset all reaches what was never opened", Pick().GetNumber("yard/Ela/tracks/Ela 1/max") == 10 && Pick().GetBool(slash));
        bool threw = false; try { y.GetBool("yard/Ela/nothing"); } catch (KeyNotFoundException) { threw = true; }
        Check("wrong name says so", threw);

        // with the railroad, and host only
        var rr = new FakeRailroad(); var own = Temp();
        SettingsPage World(IRailroad railroad)
        {
            var page = New(own); page.Railroad = railroad;
            var h = page.Tab("General").Heading("World");
            h.Number("goal", "Goal", 0, 100, 10, "").PerRailroad();
            h.Toggle("rule", "Rule", false, "").HostOnly();
            h.Toggle("mine", "Mine", false, "");
            return page;
        }
        var w = World(rr); var seen = new List<string>(); w.Changed += seen.Add;
        w.Set("goal", 40); w.Set("rule", true);
        Check("goal is in the railroad, not in the file", (float)rr.Values["goal"] == 40 && !File.ReadAllText(own).Contains("goal"));
        Check("host's rule is in both", File.ReadAllText(own).Contains("rule") && true.Equals(rr.Values["rule"]));
        Check("another railroad starts fresh", World(new FakeRailroad()).GetNumber("goal") == 10 && World(new FakeRailroad()).GetBool("rule"));
        var guestFile = own; own = Temp();
        var guest = World(new FakeRailroad { Host = false }); foreach (var v in rr.Values) ((FakeRailroad)guest.Railroad).Values[v.Key] = v.Value;
        Check("guest sees the host's values", guest.GetNumber("goal") == 40 && guest.GetBool("rule"));
        guest.Set("goal", 1); guest.Set("rule", false); guest.Set("mine", true);
        Check("guest changes only what is his", guest.GetNumber("goal") == 40 && guest.GetBool("rule") && guest.GetBool("mine"));
        Check("guest cannot click it", !guest.CanChange(guest.Find("goal")) && !guest.CanChange(guest.Find("rule")) && guest.CanChange(guest.Find("mine")));
        own = guestFile;
        var menu = World(new FakeRailroad { Open = false });
        menu.Set("goal", 5);
        Check("no railroad open: goal waits, rule works", menu.GetNumber("goal") == 10 && !menu.CanChange(menu.Find("goal")) && menu.CanChange(menu.Find("rule")));
        rr.Values["goal"] = 77f; w.RailroadChanged("goal");
        Check("a change from outside is told", seen.Last() == "goal" && w.GetNumber("goal") == 77);
        var opened = World(rr); opened.ShareWithRailroad();
        var pressed = 0; var keys = new SettingsPage("a/k", "K", "A", "1", Path.Combine(Temp(), "k.json"));
        var go = keys.Tab("T").Heading("H").Hotkey("go", "Go", "Ctrl+Y", "").OnPress(() => pressed++);
        keys.Press(k => k == "Ctrl+U"); Check("another key: nothing runs", pressed == 0);
        keys.Press(k => k == "Ctrl+Y"); Check("the hotkey runs the mod's code", pressed == 1);
        keys.Set("go", "Ctrl+U"); keys.Press(k => k == "Ctrl+U"); Check("the key the player chose runs it", pressed == 2);
        go.EnableIf(() => false); keys.Press(k => true); Check("grayed out: its key does nothing", pressed == 2);
        var untouched = new FakeRailroad(); own = Temp(); World(untouched).ShareWithRailroad();
        Check("nothing changed: nothing is added to the railroad", untouched.Values.Count == 0);
        Check("host's own values go into the railroad when it opens", true.Equals(rr.Values["rule"]));
    }
}
