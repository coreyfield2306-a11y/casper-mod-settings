# Setup guide

Put a settings screen inside your own Railroader mod. Your players download nothing extra.

You need a mod that already builds into a DLL. The kit is plain C# code that is built into that DLL.

## 1. Copy the kit

Copy the `kit` folder into your project, beside your `.csproj` file.

## 2. Add the kit to your project file

```xml
<Import Project="kit\Kit.props" />
```

Put it inside `<Project>`. If your project picks up every `.cs` file by itself (the normal kind does), also add this, so the kit is not built in twice:

```xml
<ItemGroup>
  <Compile Remove="kit\**\*.cs" />
</ItemGroup>
```

Put that group above the `Import` line.

The kit needs `<TargetFramework>net472</TargetFramework>` and `<LangVersion>8.0</LangVersion>` or higher.

## 3. Point to the game's files

Your project needs these from `Railroader\Railroader_Data\Managed`. Most mods have several of them already.

- `Railroader.dll`, `Railroader.Modding.dll`, `KeyValue.Runtime.dll`, `Core.dll`, `Newtonsoft.Json.dll`
- `UnityEngine.dll`, `UnityEngine.CoreModule.dll`, `UnityEngine.UI.dll`, `UnityEngine.UIModule.dll`, `UnityEngine.ImageConversionModule.dll`, `UnityEngine.TextRenderingModule.dll`
- `Unity.TextMeshPro.dll`, `Unity.InputSystem.dll`

And one file that does not come with the game: `0Harmony.dll` (Harmony 2). Put it in your mod's folder beside your own DLL. Harmony is free to pass on (MIT licence): put its licence text beside it, for example as `Harmony-LICENSE.txt`. In `Info.json` list only your own DLL under `assemblies`.

`examples/ExampleMod/ExampleMod.csproj` shows all of this in a project that builds.

## 4. List your settings

```csharp
using CasperSettings;
using Railroader.Modding;

public sealed class MyMod : IModEntryPoint
{
    private SettingsPage _settings;

    public void OnModLoad(IModContext context)
    {
        _settings = ModSettings.Add(context, "My Yard Mod", "Your Name", "1.0.0", page =>
        {
            var yard = page.Tab("General").Heading("Yard");
            yard.Toggle("horn", "Blow the horn", true, "The engine sounds its horn before it moves.");
            yard.Slider("speed", "Switching speed", 5, 25, 10, 1, "How fast the engine works the yard.", "mph");
        });
    }

    public void OnModUnload() => ModSettings.Remove();
}
```

Build, start the game, load a railroad and press **Ctrl+F11**. Your mod is in the list.

Call `ModSettings.Add` once, in `OnModLoad`, and `ModSettings.Remove` in `OnModUnload`.

## 5. Use the values

```csharp
bool horn = _settings.GetBool("horn");
float speed = _settings.GetNumber("speed");
```

| Setting | Read it with |
|---|---|
| Toggle | `GetBool` |
| Slider, Number | `GetNumber` |
| Text, BigText, Choice, ButtonRow, Hotkey | `GetText` |
| Checklist | `GetList` |
| Color | `GetColor` |

Run something the moment a setting changes:

```csharp
_settings.Changed += id => { if (id == "horn") BlowHorn(); };
```

Change a setting from your own code, for example after a folder window closes. The window shows the new value:

```csharp
_settings.Set("sign", "East Yard");
```

Do this on the game's main thread. `Changed` runs for it too.

## Every kind of setting

The first word is the **id**. It is how the player's choice is saved, so never change it once your mod is out. The label and the help line can be changed at any time.

```csharp
list.Toggle("horn", "Blow the horn", true, "Help line.");

//           id       label             low high start step
list.Slider("speed", "Switching speed", 5,  25,  10,   1, "Help line.", "mph");

list.Number("cut", "Most cars at once", 0, 50, 0, "0 means no limit.", "cars");

list.Text("sign", "Yard sign", "My Yard", "Help line.");

list.BigText("orders", "Standing orders", "Keep the main clear.", "Help line.", lines: 4);

list.Choice("full", "When a track is full", new[] { "Use the overflow track", "Stop and wait" },
    "Use the overflow track", "Help line.");

list.ButtonRow("side", "Work from", new[] { "East", "West", "Both" }, "Both", "Help line.");

list.Checklist("cars", "Cars to sort", new[] { "Boxcars", "Tank cars", "Flatcars" },
    new[] { "Boxcars" }, "Help line.");

list.Color("paint", "Track color", "#FF8800", "Help line.");

list.Hotkey("open", "Open the yard window", "Ctrl+Y", "Help line.").OnPress(() => OpenWindow());
```

A dropdown or checklist can also get its list from your code, for example the tracks of the loaded map:

```csharp
list.Choice("track", "Start on", () => TrackNames(), "", "Help line.");
```

## Things to click and look at

```csharp
list.Button("Start over", "Set to zero", () => Clear(), "Runs your own code.");
list.Note("Plain words. <link=\"https://example.com\">A link</link> works too.");
list.Warning("Finish the work before the passenger train is due.");
list.Picture("howto.png", 120);                 // from your mod's folder, 120 high
list.Live("Cars moved", () => moved + " of 20");
list.Progress("Work done", () => moved / 20f);  // 0 to 1
list.Custom(b => b.AddLabel("Anything the game's own screens can show."));
```

## Tabs, headings and order

What you write first is on top. There is no limit on tabs, headings or settings.

```csharp
var yard = page.Tab("General").Heading("Yard");
var more = page.Tab("General").Heading("More settings", startsOpen: false);
var keys = page.Tab("Hotkeys").Heading("Keys");
```

## Extras for any setting

```csharp
list.Toggle("kick", "Kick cars", false, "Help line.").Tag("NEW");
list.Toggle("map", "Show yard tracks", true, "Help line.").NeedsReload();
list.Slider("kickspeed", "Kick speed", 2, 8, 4, 1, "Help line.", "mph").EnableIf(() => page.GetBool("kick"));
list.Text("foreman", "Foreman", "", "Help line.").ShowIf(() => page.GetBool("kick"));
list.Number("goal", "Cars a day", 0, 500, 20, "Help line.").PerRailroad();
```

- `Tag`: a word of your own beside the label.
- `NeedsReload`: tells the player the change works after the map reloads.
- `EnableIf`: grayed out until your rule is true. `ShowIf`: hidden until it is true.
- `PerRailroad`: saved with that railroad instead of for the whole game. It can be changed only while a railroad is loaded.

## A dropdown that changes the page, and tables

```csharp
page.Tab("Yards").Heading("Yards").Pick("yard", "Yard", () => YardNames(), (yard, name) =>
{
    yard.Toggle("use", "Use this yard", true, "Every yard keeps its own settings.");
    yard.Table("tracks", "Tracks", () => TracksOf(name), (track, trackName) =>
    {
        track.Toggle("use", "In use", true, "");
        track.Choice("job", "Job", new[] { "Sort", "Store", "Overflow" }, "Sort", "");
        track.Number("max", "Cars", 0, 50, 10, "");
    });
});
```

You write one yard and one track. The kit repeats it for every name in your list. Read one cell like this:

```csharp
string job = _settings.GetText(SettingsPage.Id("yard", "Ela", "tracks", "Ela track 2", "job"));
```

## Good to know

- The player's choices are in `ModSettings\built-in\<your mod's identifier>.json` in the game's Railroader folder in Documents. One file for each mod.
- If you remove a setting in a later version, its old value is ignored. If you change the lowest or highest number, a saved value is held to the new limits.
- If several mods carry the kit, the newest copy shows the window for all of them. You never have to update for somebody else.
- The same settings are also in the game's Preferences window, on the Mods tab, and under your mod on the game's own Mods screen (Company, Settings, Mods).
- Made for single player. Not tested in multiplayer - may or may not work.
