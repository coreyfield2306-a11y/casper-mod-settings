using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using CasperSettings;

static class Program
{
    static int failed, run;
    static void Check(string name, bool ok) { run++; if (!ok) { failed++; Console.WriteLine("FAIL " + name); } }
    static string Temp() => Path.Combine(Path.GetTempPath(), "cs-test-" + Guid.NewGuid().ToString("N") + ".json");

    static SettingsPage Page(string file)
    {
        var p = new SettingsPage("test.mod", "Test Mod", "Tester", "1.0.0", file);
        var g = p.Tab("General").Heading("Switching");
        g.Toggle("horn", "Horn", true, "help");
        g.Slider("speed", "Speed", 5, 25, 10, 1, "help", "mph");
        g.Number("cut", "Cut size", 0, 50, 0, "help");
        g.Text("mark", "Mark", "ABC", "help");
        g.Choice("full", "When full", new[] { "Overflow", "Stop" }, "Overflow", "help").Tag("NEW").NeedsReload();
        p.Tab("Keys").Heading("Keys").Hotkey("open", "Open", "Ctrl+Y", "help");
        return p;
    }

    static int Main()
    {
        var file = Temp();
        var p = Page(file);
        Check("order is declaration order", string.Join(",", p.All.Select(s => s.Id)) == "horn,speed,cut,mark,full,open");
        Check("tabs and headings", p.Tabs.Select(t => t.Title).SequenceEqual(new[] { "General", "Keys" }) && p.Tabs[0].Headings[0].Title == "Switching");
        Check("defaults", p.GetBool("horn") && p.GetNumber("speed") == 10 && p.GetText("full") == "Overflow" && p.GetText("open") == "Ctrl+Y");
        Check("extras", p.Find("full").TagText == "NEW" && p.Find("full").Reload);
        Check("no file written before a change", !File.Exists(file));

        var seen = new List<string>();
        p.Changed += id => seen.Add(id);
        p.Set("speed", 99); p.Set("cut", -4); p.Set("horn", false); p.Set("full", "Nonsense"); p.Set("speed", 12.4);
        Check("clamped and stepped", p.GetNumber("speed") == 12 && p.GetNumber("cut") == 0);
        Check("bad choice ignored", p.GetText("full") == "Overflow");
        Check("changed marks", p.IsChanged("horn") && p.IsChanged("speed") && !p.IsChanged("cut"));
        Check("event only on real change", string.Join(",", seen) == "speed,horn,speed");

        var again = Page(file);
        Check("values persist", !again.GetBool("horn") && again.GetNumber("speed") == 12);
        again.Reset("speed");
        Check("reset one", again.GetNumber("speed") == 10 && !again.IsChanged("speed") && !again.GetBool("horn"));
        again.ResetAll();
        Check("reset all", again.GetBool("horn") && Page(file).GetBool("horn"));
        again.Set("speed", 20); again.Reset("speed");
        var update = new SettingsPage("test.mod", "Test Mod", "Tester", "2.0.0", file);
        update.Tab("General").Heading("Switching").Slider("speed", "Speed", 5, 25, 15, 1, "help", "mph");
        Check("after a reset a new version's default counts", update.GetNumber("speed") == 15 && !update.IsChanged("speed"));

        // a later version drops a setting and adds one: the old value is kept, the new one starts at its default
        File.WriteAllText(file, "{\"horn\":false,\"gone\":7,\"speed\":\"junk\"}");
        var later = Page(file);
        Check("junk value falls back", later.GetNumber("speed") == 10 && !later.GetBool("horn"));
        later.Set("cut", 3);
        Check("unknown keys kept", File.ReadAllText(file).Contains("gone"));

        File.WriteAllText(file, "{ not json");
        var broken = Page(file);
        Check("broken file gives defaults", broken.GetBool("horn"));
        broken.Set("horn", false);
        Check("broken file is set aside", File.Exists(file + ".bad") && File.ReadAllText(file + ".bad") == "{ not json");

        bool threw = false;
        try { p.Tab("General").Heading("Switching").Toggle("horn", "again", true, ""); } catch (ArgumentException) { threw = true; }
        Check("duplicate id refused", threw);
        Check("same tab and heading reused", p.Tabs.Count == 2 && p.Tabs[0].Headings.Count == 1);

        Check("hotkey text", Hotkey.TryParse("ctrl+f11", out var k) && k.Ctrl && !k.Shift && k.Key == "F11" && k.ToString() == "Ctrl+F11");
        Check("hotkey junk", !Hotkey.TryParse("", out _) && !Hotkey.TryParse("Ctrl+", out _));

        // several copies of the kit share one list; the newest code draws, the first of equals wins
        var shared = new Dictionary<string, object>();
        var a = new Copy(shared, "a.mod", "Apple", 1);
        var b = new Copy(shared, "b.mod", "Beta", 2);
        var c = new Copy(shared, "c.mod", "cherry", 2);
        a.Join(); b.Join(); c.Join();
        Check("newest is host, only one", !a.IsHost && b.IsHost && !c.IsHost);
        Check("list sorted by name", string.Join(",", a.Mods.Select(m => m.Name)) == "Apple,Beta,cherry");
        b.Leave();
        Check("host hands over", c.IsHost && !a.IsHost && a.Mods.Count == 2);
        a.Join();
        Check("joining twice is one entry", c.Mods.Count == 2);

        // what the window and the Preferences tab ask of another copy
        var log = new List<string>();
        var rich = new Copy(new Dictionary<string, object>(), "r.mod", "Rich", 1, "Me", "2.0", o => log.Add("page " + o), o => log.Add("flat " + o), () => "horn speed");
        rich.Join();
        rich.Mods[0].Draw("x"); rich.Mods[0].DrawFlat("y");
        Check("page and flat drawing travel", string.Join(",", log) == "page x,flat y");
        Check("search finds name or setting", rich.Mods[0].Matches("RIC") && rich.Mods[0].Matches("horn") && rich.Mods[0].Matches("") && !rich.Mods[0].Matches("zebra"));
        Check("page search text", Page(Temp()).SearchText.Contains("Cut size"));

        Options.Run(Check, Temp);
        Console.WriteLine($"{run - failed}/{run} passed");
        return failed == 0 ? 0 : 1;
    }
}
