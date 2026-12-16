using System;
using System.Collections.Generic;

namespace CasperSettings
{
    /// <summary>One mod's settings: what there is, and what the player chose.</summary>
    internal sealed class SettingsPage
    {
        public readonly string ModId, ModName, Author, Version;
        public readonly List<SettingsTab> Tabs = new List<SettingsTab>();
        public readonly List<Setting> All = new List<Setting>();
        private readonly Dictionary<string, Setting> _byId = new Dictionary<string, Setting>();
        private readonly ValueFile _file;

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

        internal void Register(Setting s)
        {
            if (string.IsNullOrEmpty(s.Id) || _byId.ContainsKey(s.Id)) throw new ArgumentException("setting id missing or used twice: " + s.Id);
            var def = s.Accept(s.Default);
            s.Default = def ?? throw new ArgumentException("bad default for setting: " + s.Id);
            _byId.Add(s.Id, s);
            All.Add(s);
        }

        /// <summary>Every label and help line, for the search box.</summary>
        public string SearchText => string.Join("\n", All.ConvertAll(s => s.Label + " " + s.Help));

        public Setting Find(string id) => _byId[id];

        public object Get(string id)
        {
            var s = _byId[id];
            return (_file.TryGet(id, out var stored) ? s.Accept(stored) : null) ?? s.Default;
        }

        public bool GetBool(string id) => (bool)Get(id);
        public float GetNumber(string id) => (float)Get(id);
        public string GetText(string id) => (string)Get(id);

        /// <summary>A value the setting cannot hold is ignored.</summary>
        public void Set(string id, object value)
        {
            var accepted = _byId[id].Accept(value);
            if (accepted == null || accepted.Equals(Get(id))) return;
            _file.Put(id, accepted);
            _file.Save();
            Changed?.Invoke(id);
        }

        public bool IsChanged(string id) => !Get(id).Equals(_byId[id].Default);
        public void Reset(string id) => Set(id, _byId[id].Default);
        public void ResetAll() { foreach (var s in All) Reset(s.Id); }
    }
}
