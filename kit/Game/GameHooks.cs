using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using UI.Builder;
using UI.ModSelection;
using UI.PreferencesWindow;
using UnityEngine;

namespace CasperSettings
{
    /// <summary>
    /// Shows the same settings on two of the game's own screens: Preferences (tab "Mods") and the mod list (company window
    /// and main menu). Every copy hooks in; only the host copy draws. A hook that no longer fits the game is left out.
    /// </summary>
    internal static class GameHooks
    {
        // The "Mods" tab is shared with other authors' mods through this list: whoever is first in it adds the tab and draws all.
        private const string TabSlot = "ashenmare.preferences-mods.v1";
        private static readonly Action<UIPanelBuilder> s_section = DrawPreferences;
        private static readonly Dictionary<string, UIState<bool>> s_open = new Dictionary<string, UIState<bool>>();
        private static Harmony s_harmony;

        private static bool IsHost => ModSettings.Self != null && ModSettings.Self.IsHost;

        public static void Install(string modId)
        {
            s_harmony = new Harmony("casper.mod-settings." + modId);
            Hook(typeof(PreferencesBuilder), "BuildTabs", nameof(AfterBuildTabs));
            Hook(typeof(ModSelectionContentBuilder), "RenderRow", nameof(AfterRenderRow));
            var list = TabList(true);
            if (!list.Contains(s_section)) list.Add(s_section);
        }

        public static void Remove()
        {
            TabList(false)?.Remove(s_section);
            s_harmony?.UnpatchAll(s_harmony.Id);
            s_harmony = null;
        }

        private static void Hook(Type type, string method, string postfix)
        {
            try
            {
                const BindingFlags any = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
                s_harmony.Patch(type.GetMethod(method, any), postfix: new HarmonyMethod(typeof(GameHooks).GetMethod(postfix, any)));
            }
            catch (Exception e) { ModSettings.Log.Error(e, "Mod Settings: no settings on the screen of " + type.Name); }
        }

        private static List<Action<UIPanelBuilder>> TabList(bool make)
        {
            var list = AppDomain.CurrentDomain.GetData(TabSlot) as List<Action<UIPanelBuilder>>;
            if (list == null && make) AppDomain.CurrentDomain.SetData(TabSlot, list = new List<Action<UIPanelBuilder>>());
            return list;
        }

        private static void AfterBuildTabs(UITabbedPanelBuilder builder)
        {
            var list = TabList(false);
            if (list == null || list.Count == 0 || list[0] != s_section) return;
            var all = list.ToArray();
            builder.AddTab("Mods", "ashenmare.mods", b => b.VScrollView(v =>
            {
                v.ConfigureLayout(null, new RectOffset(0, 4, 0, 0));
                foreach (var draw in all)
                {
                    try { draw(v); }
                    catch (Exception e) { ModSettings.Log.Error(e, "Preferences > Mods: a mod's section failed"); }
                }
            }));
        }

        private static void DrawPreferences(UIPanelBuilder b)
        {
            if (!IsHost) return;
            foreach (var mod in ModSettings.Self.Mods.Concat(new[] { HostPage.Entry }))
                b.AddExpandable(mod.Id == HostPage.Id ? "Mod Settings window" : mod.Name, Open("prefs " + mod.Id), x => mod.DrawFlat(x), ExpandableStyle.SectionHeader);
        }

        private static void AfterRenderRow(UIPanelBuilder builder, ModRow row)
        {
            if (!IsHost) return;
            var id = row.Identifier;
            var mod = ModSettings.Self.Mods.FirstOrDefault(m => m.Id == id);
            if (mod != null) builder.AddExpandable("Settings", Open("row " + id), x => mod.DrawFlat(x));
        }

        private static UIState<bool> Open(string key)
        {
            if (!s_open.TryGetValue(key, out var state)) s_open[key] = state = new UIState<bool>(false);
            return state;
        }
    }
}
