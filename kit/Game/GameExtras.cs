using System;
using Helpers;
using UI.Builder;
using UnityEngine;

namespace CasperSettings
{
    /// <summary>The parts of the kit a modder calls that need the game's own types.</summary>
    internal static class GameExtras
    {
        /// <summary>A space of your own: draw anything the game's screens can show.</summary>
        public static Setting Custom(this SettingsList list, Action<UIPanelBuilder> draw, string searchWords = "") =>
            list.Put(new Setting { Kind = SettingKind.Custom, Help = searchWords, Draw = b => draw((UIPanelBuilder)b) });

        public static Color GetColor(this SettingsPage page, string id) =>
            ColorHelper.TryColorFromHex(page.GetText(id), out var color) ? color : Color.white;
    }
}
