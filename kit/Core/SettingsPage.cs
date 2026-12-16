using System;
using System.Collections.Generic;
using System.Linq;

namespace CasperSettings
{
    /// <summary>One mod's settings: what there is, and what the player chose.</summary>
    internal sealed class SettingsPage
    {
        public readonly string ModId, ModName, Author, Version;
        public readonly List<SettingsTab> Tabs = new List<SettingsTab>();
        /// <summary>Every setting that holds a value, without those of table rows and picks that were not asked for yet.</summary>
        public readonly List<Setting> All = new List<Setting>();
        private readonly Dictionary<string, Setting> _byId = new Dictionary<string, Setting>();
        private readonly ValueFile _file;
        internal IRailroad Railroad;
        /// <summary>The mod's folder, for pictures.</summary>
        internal string Folder = "";

        /// <summary>Raised with the setting's id after its value really changed and was saved.</summary>
        public event Action<string> Changed;

        public SettingsPage(string modId, string modName, string author, string version, string valuesPath)
        {
            ModId = modId; ModName = modName; Author = author; Version = version;
            _file = new ValueFile(valuesPath);
        }

        public SettingsTab Tab(string title)
        {
            var found = Tabs.Find(t => t.Title == title);
            if (found == null) Tabs.Add(found = new SettingsTab(this, title));
            return found;
        }

        /// <summary>The id of a setting in a table or pick: Id("yard", "Bryson", "use").</summary>
        public static string Id(params string[] parts) => string.Join("/", parts.Select(Safe));
        internal static string Safe(string name) => name.Replace('/', '_');

        internal void Register(Setting s, string prefix, string id)
        {
            if (string.IsNullOrEmpty(id) || id.Contains("/")) throw new ArgumentException("setting id missing or with a slash: " + id);
            s.Id = prefix + id;
            if (_byId.ContainsKey(s.Id)) throw new ArgumentException("setting id used twice: " + s.Id);
            if (s.HasValue)
            {
                s.Default = s.Accept(s.Default) ?? throw new ArgumentException("bad default for setting: " + s.Id);
                All.Add(s);
            }
            _byId.Add(s.Id, s);
        }

        /// <summary>Every label and help line, for the search box.</summary>
        public string SearchText => string.Join("\n", Tabs.SelectMany(t => t.Headings).SelectMany(h => h.Items).SelectMany(Words));

        private static IEnumerable<string> Words(Setting s) =>
            new[] { s.Label + " " + s.Help }.Concat(s.KnownSections.SelectMany(x => x.Items).SelectMany(Words));

        public Setting Find(string id)
        {
            if (_byId.TryGetValue(id, out var found)) return found;
            var parts = id.Split('/');
            for (int i = 1; i + 1 < parts.Length; i += 2) // "yard/Bryson/use": the pick makes the settings of a name when they are first asked for
                if (_byId.TryGetValue(string.Join("/", parts, 0, i), out var group) && group.HasSections) group.Section(parts[i]);
            return _byId.TryGetValue(id, out found) ? found : throw new KeyNotFoundException("no setting with the id " + id);
        }

        private bool InWorld => Railroad != null && Railroad.Open;
        private bool Guest => InWorld && !Railroad.Host;

        public object Get(string id)
        {
            var s = Find(id);
            object stored = null;
            if (s.WithRailroad || (s.HostRule && Guest)) { if (InWorld) Railroad.TryGet(id, out stored); }
            else _file.TryGet(id, out stored);
            return (stored == null ? null : s.Accept(stored)) ?? s.Default;
        }

        public bool GetBool(string id) => (bool)Get(id);
        public float GetNumber(string id) => (float)Get(id);
        public string GetText(string id) => (string)Get(id);
        /// <summary>What is ticked in a checklist.</summary>
        public List<string> GetList(string id) => GetText(id).Split(new[] { '\n' }, StringSplitOptions.RemoveEmptyEntries).ToList();

        /// <summary>A value the setting cannot hold, or a change this player may not make, is ignored.</summary>
        public void Set(string id, object value)
        {
            var s = Find(id);
            var accepted = s.Accept(value);
            if (accepted == null || !Allowed(s) || accepted.Equals(Get(id))) return;
            if (!s.WithRailroad)
            {
                // Back at the default: nothing is kept, so a better default in a later version reaches the player.
                if (accepted.Equals(s.Default)) _file.Drop(id); else _file.Put(id, accepted);
                _file.Save();
            }
            if (InWorld && (s.WithRailroad || s.HostRule)) Railroad.Put(id, accepted);
            Changed?.Invoke(id);
        }

        /// <summary>Runs the code of every hotkey that pressed says went down.</summary>
        internal void Press(Func<string, bool> pressed, Action<Setting, Exception> failed = null)
        {
            for (int i = 0; i < All.Count; i++) // the code that runs may add to the list
            {
                var s = All[i];
                if (s.Kind != SettingKind.Hotkey || s.Click == null || !s.Enabled || !pressed(GetText(s.Id))) continue;
                try { s.Click(); }
                catch (Exception e) { if (failed == null) throw; failed(s, e); }
            }
        }

        public void SetChecked(string id, string name, bool ticked) =>
            Set(id, ticked ? GetList(id).Concat(new[] { name }) : GetList(id).Where(n => n != name));

        private bool Allowed(Setting s) => s.WithRailroad ? InWorld && !Guest : !(s.HostRule && Guest);

        /// <summary>False: the setting is shown grayed out.</summary>
        public bool CanChange(Setting s) => Allowed(s) && s.Enabled;

        /// <summary>Why a setting cannot be changed now, or "".</summary>
        public string WhyNot(Setting s) =>
            Allowed(s) ? "" : Guest ? "Only the host can change this." : "Load a railroad to change this.";

        public bool IsChanged(string id) => !Get(id).Equals(Find(id).Default);
        public void Reset(string id) => Set(id, Find(id).Default);
        public void ResetAll() { foreach (var id in Stored()) Reset(id); }

        /// <summary>The railroad was just opened by the host: the rules of this player count for everybody.</summary>
        internal void ShareWithRailroad()
        {
            if (!InWorld || Guest) return;
            foreach (var id in Stored())
                if (Find(id).HostRule && !Get(id).Equals(Railroad.TryGet(id, out var there) ? Find(id).Accept(there) : Find(id).Default)) Railroad.Put(id, Get(id));
        }

        /// <summary>A value in the railroad was changed by somebody else.</summary>
        internal void RailroadChanged(string id) { if (Known(id)) Changed?.Invoke(id); }

        // Every setting seen so far, and those with a stored value that nobody asked for yet.
        private List<string> Stored() =>
            All.Select(s => s.Id).Concat(_file.Keys.Where(Known)).Concat(InWorld ? Railroad.Ids.Where(Known) : new string[0]).ToList().Distinct().ToList();

        private bool Known(string id)
        {
            try { return Find(id).HasValue; }
            catch (KeyNotFoundException) { return false; } // of another version
        }
    }
}
