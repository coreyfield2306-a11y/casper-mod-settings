using System.Collections.Generic;

namespace CasperSettings
{
    /// <summary>The values kept with the loaded railroad. In multiplayer every player has the host's.</summary>
    internal interface IRailroad
    {
        bool Open { get; }
        bool Host { get; }
        IEnumerable<string> Ids { get; }
        bool TryGet(string id, out object value);
        void Put(string id, object value);
    }
}
