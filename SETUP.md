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

The kit needs `<TargetFramework>net472</TargetFramework>` and `<LangVersion>8.0</LangVersion>` or higher. Write the language version down: without it a net472 project gets an older one that is too low.

## 3. Point to the game's files

Your project needs these from `Railroader\Railroader_Data\Managed`. Most mods have several of them already.

- `Railroader.dll`, `Railroader.Modding.dll`, `KeyValue.Runtime.dll`, `Core.dll`, `Newtonsoft.Json.dll`
- `UnityEngine.dll`, `UnityEngine.CoreModule.dll`, `UnityEngine.UI.dll`, `UnityEngine.UIModule.dll`, `UnityEngine.ImageConversionModule.dll`, `UnityEngine.TextRenderingModule.dll`
- `Unity.TextMeshPro.dll`, `Unity.InputSystem.dll`

If your project turns the automatic references off (as the example does with `NoStdLib`), also point to `mscorlib.dll`, `netstandard.dll`, `System.dll` and `System.Core.dll` from the same folder.

And one file that does not come with the game: `0Harmony.dll` (Harmony 2). Put it in your mod's folder beside your own DLL. Harmony is free to pass on (MIT licence): put its licence text beside it, for example as `Harmony-LICENSE.txt`, or in the notices file you already have. In `Info.json` list only your own DLL under `assemblies`.

`examples/ExampleMod/ExampleMod.csproj` shows all of this in a project that builds. Put `0Harmony.dll` beside it first. If your game is not in the usual Steam folder, change `GameManagedDir` in `Directory.Build.props`.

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

If the page cannot be made, for example because an id is used twice, `Add` throws an error that says why. To keep the rest of your mod running then, catch it, write it to `context.Log`, call `ModSettings.Remove()` and go on with your own starting values.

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

`Changed` does **not** run for what was saved before: the player's choices are simply there after `ModSettings.Add`. If your mod has to do something with them, do it once yourself right after `Add`:

```csharp
_settings = ModSettings.Add(/* ... */);
UseSettings();                              // once, with what the player chose before
_settings.Changed += id => UseSettings();   // and after every change
```

Change a setting from your own code, for example after a folder window closes. The window shows the new value:

```csharp
_settings.Set("sign", "East Yard");
```

Do this on the game's main thread. `Changed` runs for it too.

If the real value lives somewhere else, for example in a preference that several mods share, call `Set` with it after `Add` and **before** you add your code to `Changed`. The row does not follow later changes from outside by itself.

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
//           label         on the button  your code     help line
list.Button("Start over", "Set to zero", () => Clear(), "Runs your own code.");
list.Note("Plain words. <link=\"https://example.com\">A link</link> works too.");
list.Warning("Finish the work before the passenger train is due.");
list.Picture("howto.png", 120);                 // from your mod's folder, 120 high
//         label         the text, asked again and again
list.Live("Cars moved", () => moved + " of 20");
list.Progress("Work done", () => moved / 20f);  // 0 to 1
list.Custom(b => b.AddLabel("Anything the game's own screens can show."));
```

A switch that only starts something and then turns itself off again is better as a `Button`.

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
- `HostOnly`: in multiplayer the host's value counts for everybody and only the host can change it (not tested, see below).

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

## Coming from another settings mod

Take all of it out: its line in `Info.json` (under `required`, and under `after`), its DLL in your project file, its old code, and its name in your readme. The players' old choices are not carried over, so tell them to set them once more.

## Licence

MIT: use the kit in any mod, change it, pass it on. The one condition is that its copyright and licence text go along. Put the text of `kit/LICENSE.txt` beside your DLL, for example in the same file as the Harmony licence. Your own mod keeps any licence you like.

## Good to know

- A **Reset** button shows up beside every setting that was changed, and **Reset all** is at the top. They put back the starting values you gave. You write nothing for it. If you give a setting a better starting value in a later version, every player who never changed it gets the new one.
- The page arranges itself when the player makes the window smaller or larger. If your tabs do not fit side by side they become one dropdown, a `ButtonRow` that is too long does the same, and a slider unit that does not fit in the knob (`trains`, or `mph` with numbers over 99) moves behind the name. Short names still look best.
- A line about the whole page goes in a `Note` at the top of the first heading.
- The files in `kit\Core` build without the game (they only need `Newtonsoft.Json.dll`), so you can test your page offline: `new SettingsPage(id, name, author, version, file)`. Build those files into a small .NET 8 test project of their own. Your finished mod DLL itself does not run outside the game.
- The player's choices are in `ModSettings\built-in\<your mod's identifier>.json` in the game's Railroader folder in Documents. One file for each mod.
- If you remove a setting in a later version, its old value is ignored. If you change the lowest or highest number, a saved value is held to the new limits.
- If several mods carry the kit, the newest copy shows the window for all of them. You never have to update for somebody else.
- The same settings are also in the game's Preferences window, on the Mods tab, and under your mod on the game's own Mods screen (Company, Settings, Mods).
- Made for single player. Not tested in multiplayer - may or may not work.
