using System;
using System.Collections.Generic;
using System.Linq;
using UI.Builder;
using UI.Windows;
using UnityEngine;

namespace CasperSettings
{
    /// <summary>The one window: mods on the left, the chosen mod's page on the right. Drawn by the host copy.</summary>
    internal static class SettingsWindow
    {
        private const string Id = "casper.mod-settings";
        private static readonly UIState<string> s_selected = new UIState<string>(null);
        private static string s_filter = "";

        public static void Toggle()
        {
            var windows = WindowManager.Shared;
            if (windows == null) return; // main menu: no windows there
            if (windows.IsWindowOpen(Id)) { windows.CloseWindow(Id); return; }
            try
            {
                // Registered on every open: the game forgets custom windows when a map unloads, and the host copy can change.
                var definition = new CustomWindowDefinition
                {
                    Identifier = Id, Title = "Mod Settings", BuilderAction = Build,
                    Config = WindowConfig.Resizable(new Vector2Int(900, 620), new Vector2Int(700, 400)),
                };
                windows.RegisterCustomWindow(definition);
                // The game keeps a closed window with its old page and its old owner: give it the new ones.
                var kept = windows.GetCustomWindow(Id);
                if (kept != null) { kept.Initialize(Id, definition); kept.Show(); }
                else windows.ShowWindow(Id);
            }
            catch (Exception e) { ModSettings.Log.Error(e, "Mod Settings window could not open"); }
        }

        public static void Close()
        {
            if (WindowManager.Shared != null && WindowManager.Shared.IsWindowOpen(Id)) WindowManager.Shared.CloseWindow(Id);
        }

        private static void Build(UIPanelBuilder builder)
        {
            UIPanelBuilder? list = null;
            builder.AddFilterField(s_filter, text => { s_filter = text ?? ""; list?.Rebuild(); }, "Search mods or settings", true).Height(30f);
            builder.Spacer(6f);
            builder.AddRebuildableSection(b =>
            {
                list = b;
                var mods = ModSettings.Self.Mods.Concat(new[] { HostPage.Entry }).Where(m => m.Matches(s_filter)).ToList();
                if (mods.Count == 0) { b.AddLabelEmptyState("No mod or setting matches."); return; }
                if (mods.All(m => m.Id != s_selected.Value)) s_selected.Value = mods[0].Id;
                var rows = mods.Select(m => new UIPanelBuilder.ListItem<Copy.Entry>(m.Id, m, null, m.Name)).ToList();
                b.AddListDetail(rows, s_selected, DrawPage, ListWidth()).FlexibleHeight();
            });
        }

        // Room for the longest name in the list, also while it is picked and bold. A very long one still ends in dots.
        private static float ListWidth() => Mathf.Clamp(ModSettings.Self.Mods.Max(m => m.Name.Length) * 9.6f + 28f, 230f, 300f);

        private static void DrawPage(UIPanelBuilder b, Copy.Entry mod)
        {
            if (mod == null) return;
            try { mod.Draw(b); }
            catch (Exception e)
            {
                ModSettings.Log.Error(e, "Mod Settings: the page of " + mod.Name + " could not be drawn");
                b.AddLabel("This mod's settings could not be shown.");
            }
        }
    }
}
