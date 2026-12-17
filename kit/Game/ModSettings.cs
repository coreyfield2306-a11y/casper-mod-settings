using System;
using System.IO;
using Game.HomeDirectory;
using Railroader.Modding;
using UnityEngine;

namespace CasperSettings
{
    /// <summary>
    /// What a mod calls. Add in OnModLoad, Remove in OnModUnload:
    /// <code>
    /// _settings = ModSettings.Add(context, "My Mod", "Me", "1.0.0", page =>
    /// {
    ///     var h = page.Tab("General").Heading("Basics");
    ///     h.Toggle("horn", "Blow the horn", true, "The engine sounds its horn before it moves.");
    /// });
    /// bool horn = _settings.GetBool("horn");
    /// </code>
    /// </summary>
    internal static class ModSettings
    {
        /// <summary>Raise with every change to the kit. The highest revision installed shows the window.</summary>
        public const int Revision = 3;

        internal static Copy Self { get; private set; }
        internal static IModLogger Log { get; private set; }
        private static GameObject _runner;
        private static RailroadStore s_railroad;

        public static SettingsPage Add(IModContext context, string name, string author, string version, Action<SettingsPage> describe)
        {
            Log = context.Log;
            var page = new SettingsPage(context.ModIdentifier, name, author, version, ValuesPath(context.ModIdentifier)) { Folder = context.ModDirectory };
            describe(page);
            s_railroad = new RailroadStore(page);
            page.Railroad = s_railroad;
            var view = new PageView(page);
            Self = new Copy(Copy.SharedList(), context.ModIdentifier, name, Revision, author, version, view.Draw, new PageView(page, true).DrawFlat, () => page.SearchText);
            Self.Join();
            GameHooks.Install(context.ModIdentifier);
            _runner = new GameObject("ModSettings " + context.ModIdentifier);
            UnityEngine.Object.DontDestroyOnLoad(_runner);
            _runner.AddComponent<KeyWatcher>().Page = page;
            return page;
        }

        public static void Remove()
        {
            if (Self == null) return;
            if (Self.IsHost) SettingsWindow.Close();
            Self.Leave();
            Self = null;
            GameHooks.Remove();
            s_railroad.Dispose();
            UnityEngine.Object.Destroy(_runner);
        }

        /// <summary>One file per mod, in a folder of its own beside the game's other files: ModSettings\built-in\author\mod.json.</summary>
        internal static string ValuesPath(string modId) =>
            Path.Combine(UserPaths.RailroaderDirectory, "ModSettings", "built-in", modId.Replace('/', Path.DirectorySeparatorChar) + ".json");
    }
}
