using CasperSettings;
using Railroader.Modding;

namespace ExampleMod
{
    /// <summary>A mod that does nothing but have settings. Copy the parts you need.</summary>
    public sealed class Entry : IModEntryPoint
    {
        private SettingsPage _settings;

        public void OnModLoad(IModContext context)
        {
            _settings = ModSettings.Add(context, "Example Yard Mod", "Example Author", "1.0.0", page =>
            {
                var switching = page.Tab("General").Heading("Switching");
                switching.Toggle("horn", "Blow the horn while working", true, "The engine sounds its horn before it moves.");
                switching.Slider("speed", "Switching speed", 5, 25, 10, 1, "How fast the engine works the yard.", "mph");
                switching.Choice("full", "When a track is full", new[] { "Use the overflow track", "Stop and wait" }, "Use the overflow track", "Where the next car goes instead.");
                switching.Toggle("kick", "Kick cars", false, "Shove, then let the car roll in on its own.").Tag("NEW");
                switching.Toggle("map", "Show yard tracks on the map", true, "Colours the yard on the map.").NeedsReload();

                var more = page.Tab("General").Heading("More settings", startsOpen: false);
                more.Number("cut", "Most cars at once", 0, 50, 0, "0 means no limit.");
                more.Text("sign", "Yard sign", "Example Yard", "The name shown on the sign.");

                page.Tab("Hotkeys").Heading("Keys").Hotkey("open", "Open the yard window", "Ctrl+Y", "Click the box, then press the keys you want.");
            });
            _settings.Changed += id => context.Log.Info("changed " + id + " to " + _settings.Get(id));
        }

        public void OnModUnload() => ModSettings.Remove();
    }
}
