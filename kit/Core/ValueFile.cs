using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace CasperSettings
{
    /// <summary>
    /// The player's choices, one JSON file per mod. Keys this version does not know are kept. A file that cannot be
    /// read is copied to ".bad" before it is ever written over.
    /// </summary>
    internal sealed class ValueFile
    {
        private readonly string _path;
        private readonly JObject _values;

        public ValueFile(string path)
        {
            _path = path;
            _values = new JObject();
            if (!File.Exists(path)) return;
            try { _values = JObject.Parse(File.ReadAllText(path)); }
            catch (JsonException) { File.Copy(path, path + ".bad", true); }
        }

        public bool TryGet(string key, out object value)
        {
            value = (_values[key] as JValue)?.Value;
            return value != null;
        }

        public List<string> Keys => _values.Properties().Select(p => p.Name).ToList();

        public void Put(string key, object value) => _values[key] = new JValue(value);
        public void Drop(string key) => _values.Remove(key);

        public void Save()
        {
            var folder = Path.GetDirectoryName(Path.GetFullPath(_path));
            Directory.CreateDirectory(folder);
            var temp = _path + ".tmp";
            File.WriteAllText(temp, _values.ToString(Formatting.Indented));
            if (File.Exists(_path)) File.Replace(temp, _path, null);
            else File.Move(temp, _path);
        }
    }
}
