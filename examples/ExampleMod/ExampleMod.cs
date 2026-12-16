using System.Collections.Generic;
using System.Linq;
using CasperSettings;
using Railroader.Modding;

namespace ExampleMod
{
    /// <summary>A mod that does nothing but have settings: one of every kind. Copy the parts you need.</summary>
    public sealed class Entry : IModEntryPoint
    {
        private SettingsPage _settings;
        private int _clicks;

        public void OnModLoad(IModContext context)
        {
            _settings = ModSettings.Add(context, "Example Yard Mod", "Example Author", "1.0.0", page =>
            {
                var switching = page.Tab("General").Heading("Switching");
                switching.Toggle("horn", "Blow the horn while working", true, "The engine sounds its horn before it moves.");
                switching.Slider("speed", "Switching speed", 5, 25, 10, 1, "How fast the engine works the yard.", "mph");
                switching.Choice("full", "When a track is full", new[] { "Use the overflow track", "Stop and wait" }, "Use the overflow track", "Where the next car goes instead.");
                switching.Toggle("kick", "Kick cars", false, "Shove, then let the car roll in on its own.").Tag("NEW");
                switching.Slider("kickspeed", "Kick speed", 2, 8, 4, 1, "Works when Kick cars is on.", "mph").EnableIf(() => page.GetBool("kick"));
                switching.Toggle("map", "Show yard tracks on the map", true, "Colors the yard on the map.").NeedsReload();

                var more = page.Tab("General").Heading("More settings", startsOpen: false);
                more.Number("cut", "Most cars at once", 0, 50, 0, "0 means no limit.", "cars");
                more.Text("sign", "Yard sign", "Example Yard", "The name shown on the sign.");

                var all = page.Tab("Everything").Heading("Choices");
                all.ButtonRow("side", "Work from", new[] { "East", "West", "Both" }, "Both", "One click each.");
                all.Checklist("cars", "Cars to sort", new[] { "Boxcars", "Tank cars", "Flatcars" }, new[] { "Boxcars" }, "Tick as many as you like.");
                all.Color("paint", "Track color", "#FF8800", "Used on the map.");
                all.BigText("orders", "Standing orders", "Keep the main clear.", "Shown to the crew.", 3);
                all.Text("secret", "Only when you work both sides", "Hello", "Hidden otherwise.").ShowIf(() => page.GetText("side") == "Both");

                var look = page.Tab("Everything").Heading("Things to click and look at");
                look.Picture("example.png", 60);
                look.Note("Plain words, for example how this works.");
                look.Warning("A warning stands out.");
                look.Button("Count", "Count up", () => _clicks++, "Runs your own code.");
                look.Live("Counted so far", () => _clicks + " times");
                look.Progress("Half of ten", () => _clicks / 10f);
                look.Custom(b => b.AddLabel("<i>This line was drawn by the mod itself.</i>"), "own drawing");

                page.Tab("Yards").Heading("Yards").Pick("yard", "Yard", () => new[] { "Bryson", "Ela" }, (yard, name) =>
                {
                    yard.Toggle("use", "Use this yard", true, "Every yard keeps its own settings.");
                    yard.Table("tracks", "Tracks", () => Enumerable.Range(1, 3).Select(n => name + " track " + n), (track, trackName) =>
                    {
                        track.Toggle("use", "In use", true, "Cars may be put here.");
                        track.Choice("job", "Job", new[] { "Sort", "Store", "Overflow" }, "Sort", "What the track is for.");
                        track.Number("max", "Cars", 0, 50, 10, "Most cars on this track.");
                        track.Button("", "Empty", () => _clicks = 0);
                    });
                }, "The settings below change with it.");

                var world = page.Tab("Railroad").Heading("Railroad");
                world.Number("goal", "Cars a day", 0, 500, 20, "Every railroad has its own.").PerRailroad();
                world.Toggle("rule", "Only crews may sort", false, "The host decides for everybody.").HostOnly();

                page.Tab("Hotkeys").Heading("Keys").Hotkey("open", "Open the yard window", "Ctrl+Y", "Click the box, then press the keys you want.").OnPress(() => _clicks++);
            });
            _settings.Changed += id => context.Log.Info("changed " + id + " to " + _settings.Get(id));
        }

        public void OnModUnload() => ModSettings.Remove();
    }
}
