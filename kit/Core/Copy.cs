using System;
using System.Collections.Generic;
using System.Linq;

namespace CasperSettings
{
    /// <summary>
    /// One mod's copy of the kit among all of them. Copies are separate types in separate DLLs, so they share only plain
    /// .NET objects. PROTOCOL 1, FIXED FOREVER: a dictionary keyed by mod id, each value a dictionary with
    /// "name", "author", "version" (string), "revision", "order" (int), "draw" and "flat" (Action&lt;object&gt;, given a boxed
    /// UI.Builder.UIPanelBuilder: the full page, and the page without tabs), "search" (Func&lt;string&gt;).
    /// Keys may be added, never renamed or retyped.
    /// </summary>
    internal sealed class Copy
    {
        public const string Slot = "casper.mod-settings.v1";

        /// <summary>One entry of the shared list as another copy published it.</summary>
        internal sealed class Entry
        {
            public string Id, Name, Author, Version;
            public Action<object> Draw, DrawFlat;
            public Func<string> Search;

            public bool Matches(string filter) => string.IsNullOrEmpty(filter)
                || Name.IndexOf(filter, StringComparison.OrdinalIgnoreCase) >= 0
                || Words().IndexOf(filter, StringComparison.OrdinalIgnoreCase) >= 0;

            // One mod that fails must not empty the list for the others.
            private string Words()
            {
                try { return Search() ?? ""; }
                catch (Exception) { return ""; }
            }
        }

        private readonly Dictionary<string, object> _shared;
        private readonly string _id, _name, _author, _version;
        private readonly int _revision;
        private readonly Action<object> _draw, _flat;
        private readonly Func<string> _search;

        public Copy(Dictionary<string, object> shared, string id, string name, int revision, string author = "", string version = "", Action<object> draw = null, Action<object> flat = null, Func<string> search = null)
        {
            _shared = shared; _id = id; _name = name; _revision = revision; _author = author; _version = version; _draw = draw ?? (_ => { });
            _flat = flat ?? _draw; _search = search ?? (() => "");
        }

        public static Dictionary<string, object> SharedList()
        {
            var list = AppDomain.CurrentDomain.GetData(Slot) as Dictionary<string, object>;
            if (list == null) AppDomain.CurrentDomain.SetData(Slot, list = new Dictionary<string, object>());
            return list;
        }

        public void Join()
        {
            int order = _shared.TryGetValue(_id, out var old) ? (int)((Dictionary<string, object>)old)["order"]
                : Records().Select(r => (int)r.Value["order"]).DefaultIfEmpty(0).Max() + 1;
            _shared[_id] = new Dictionary<string, object>
            {
                ["name"] = _name, ["author"] = _author, ["version"] = _version,
                ["revision"] = _revision, ["order"] = order, ["draw"] = _draw, ["flat"] = _flat, ["search"] = _search,
            };
        }

        public void Leave() => _shared.Remove(_id);

        /// <summary>True for the one copy that shows the window and listens for the hotkey: newest code, then first in.</summary>
        public bool IsHost =>
            Records().OrderByDescending(r => (int)r.Value["revision"]).ThenBy(r => (int)r.Value["order"]).Select(r => r.Key).FirstOrDefault() == _id;

        public List<Entry> Mods => Records()
            .Select(r => new Entry
            {
                Id = r.Key, Name = (string)r.Value["name"], Author = (string)r.Value["author"],
                Version = (string)r.Value["version"], Draw = (Action<object>)r.Value["draw"],
                DrawFlat = (Action<object>)r.Value["flat"], Search = (Func<string>)r.Value["search"],
            })
            .OrderBy(e => e.Name, StringComparer.OrdinalIgnoreCase).ToList();

        private IEnumerable<KeyValuePair<string, Dictionary<string, object>>> Records() =>
            _shared.Select(p => new KeyValuePair<string, Dictionary<string, object>>(p.Key, (Dictionary<string, object>)p.Value));
    }
}
