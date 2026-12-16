using System;
using System.Collections.Generic;
using System.Linq;
using Game.AccessControl;
using Game.Events;
using Game.State;
using KeyValue.Runtime;

namespace CasperSettings
{
    /// <summary>
    /// Keeps a mod's per-railroad and host-only values in the game's own save. The game writes them with the railroad, sends
    /// them to every player and lets only the host change them. Nothing is added to a save before there is a value to keep.
    /// </summary>
    internal sealed class RailroadStore : IRailroad, IDisposable
    {
        private readonly SettingsPage _page;
        private readonly string _id;
        private readonly IDisposable _loaded, _unloading;
        private KeyValueStorage _store;
        private bool _quiet;

        public RailroadStore(SettingsPage page)
        {
            _page = page;
            _id = "casper.mod-settings/" + page.ModId;
            _loaded = EventBus.Subscribe<PropertiesDidRestore>(_ => Loaded()); // before the game calls the mods' OnWorldLoad
            _unloading = EventBus.Subscribe<MapWillUnloadEvent>(_ => { Open = false; _store = null; });
        }

        public bool Open { get; private set; }
        public bool Host => StateManager.IsHost;
        public IEnumerable<string> Ids => _store == null ? new List<string>() : _store.Keys.ToList();

        public bool TryGet(string id, out object value)
        {
            var v = _store == null ? Value.Null() : _store.Get(id);
            value = v.Type == KeyValue.Runtime.ValueType.Bool ? v.BoolValue
                : v.Type == KeyValue.Runtime.ValueType.Float || v.Type == KeyValue.Runtime.ValueType.Int ? v.FloatValue
                : v.Type == KeyValue.Runtime.ValueType.String ? (object)v.StringValue : null;
            return value != null;
        }

        public void Put(string id, object value)
        {
            if (_store == null) Register();
            _quiet = true;
            try { _store.Set(id, value is bool b ? Value.Bool(b) : value is float f ? Value.Float(f) : Value.String((string)value)); }
            finally { _quiet = false; }
        }

        public void Dispose() { _loaded.Dispose(); _unloading.Dispose(); }

        private void Loaded()
        {
            try
            {
                _store = null;
                Open = true;
                if (!Host || StateManager.Shared.KeyValueObjectForId(_id) != null) Register();
                _page.ShareWithRailroad();
            }
            catch (Exception e) { ModSettings.Log.Error(e, "Mod Settings: the values kept with this railroad could not be read"); }
        }

        private void Register()
        {
            var store = new KeyValueStorage();
            // The game reports new keys here and changed values only to whoever watches that key.
            store.ObserveKeyChanges((id, change) => { if (change == KeyChange.Add) store.Observe(id, _ => Told(id), false); });
            _quiet = true;
            try { StateManager.Shared.RegisterPropertyObject(_id, store, AuthorizationRequirement.HostOnly); } // fills in what the save had
            finally { _quiet = false; }
            _store = store;
        }

        private void Told(string id) { if (!_quiet) _page.RailroadChanged(id); }
    }
}
