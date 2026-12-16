# You are an AI assistant. Put this settings screen into the user's Railroader mod.

The person who gave you this file makes mods for the game Railroader (Unity, C#, .NET Framework 4.7.2). This one file holds everything you need: these instructions, the setup guide, a complete example mod, and the full source code of the kit. You need no other download.

## What the kit does

The kit is C# source code that is built into the mod's own DLL. It gives the mod a page in a settings window inside the game. Players open the window with Ctrl+F11 and download nothing extra. If several mods carry the kit, they find each other and share one window.

## What to do, in this order

1. **Look at the mod first.** Find its `.csproj`, its `Info.json`, the class that implements `IModEntryPoint`, and every place that holds a value a player may want to change. If you cannot see the files, ask the user to paste those.
2. **Agree on the settings.** Show the user a short list: label, kind of setting, starting value, lowest and highest value, which tab and heading. Ask what is missing. The user decides the names, the order and the look.
3. **Put the kit in the project.** Create the folder `kit` beside the `.csproj` and write every file from the part "Kit source code" below, with the same names and folders and without changing anything. If you can run a script, cut the files out of this file with it instead of typing them again.
4. **Change the project file** as the setup guide says: the `Import` line, `Compile Remove` if the project picks up `.cs` files by itself, the language version, the references, and `0Harmony.dll`.
5. **Write the settings page** with `ModSettings.Add` in `OnModLoad`, and `ModSettings.Remove` in `OnModUnload`.
6. **Use the values** in the mod's own code instead of the old fixed numbers. Read them when they are needed, or react to `Changed`. `Changed` does not run for values saved earlier: apply them once yourself after `Add`.
7. **Build it** and fix what the compiler reports. Then tell the user how to check it: start the game, load a railroad, press Ctrl+F11.

## Rules

- Never edit the files in `kit`. If something seems to be missing, use `Custom`, or tell the user.
- Use only what is in this file. Do not invent methods. If you are not sure a method exists, search the kit source code below.
- A setting's id is how the player's choice is saved. Use short, plain ids, every id once for each page, and never rename one after the mod is released.
- Every setting gets a label a player understands and one short help line. No code words.
- Put the most used settings first. Put rarely used ones under a heading with `startsOpen: false`.
- A slider or number needs sensible limits. A `Choice` must start on one of its own choices.
- Read the map (tracks, yards, industries) inside the `() =>` lists and not in `OnModLoad`: no railroad is loaded yet at that moment.
- Call `Set`, and everything that touches the game, only on the game's main thread.
- In `Info.json` list only the mod's own DLL under `assemblies`. Ship `0Harmony.dll`, its licence text and the text of `kit/LICENSE.txt` beside it. Never ship the game's own files.
- If the mod used another settings mod before, remove that requirement from `Info.json` (under `required`, and under `after` if it is there) only after every one of its settings is on the new page.
- Do not say that it works until it was built and the user has seen the page in the game.

## If something goes wrong

| What you see | Usual cause |
|---|---|
| Types are defined twice | The project picks up the kit's files by itself as well: add the `Compile Remove` lines above the `Import` |
| `HarmonyLib` not found when building | The reference to `0Harmony.dll` is missing |
| The mod does not load, the log names `0Harmony` | `0Harmony.dll` is not in the mod's folder |
| The mod does not load at all | DLL mods are off: Preferences, Features, Allow DLL Mods, then restart the game |
| Ctrl+F11 does nothing | No railroad is loaded, or `ModSettings.Add` was never reached: look in the game's log |
| A value goes back to its start | The id was changed, or the saved value is outside the new limits |
