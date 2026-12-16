using System;
using UnityEngine;

namespace CasperSettings
{
    /// <summary>Draws a row again when what it shows has changed: its value, a rule, a live line, the names in a list.</summary>
    internal sealed class RowWatcher : MonoBehaviour
    {
        private Func<string> _state;
        private Action _changed;
        private string _last;
        private float _next;

        public static void On(GameObject row, Func<string> state, Action changed)
        {
            var w = row.AddComponent<RowWatcher>();
            w._state = state; w._changed = changed; w._last = state();
        }

        private void Update()
        {
            if (Time.unscaledTime < _next) return;
            _next = Time.unscaledTime + 0.5f;
            var now = _state();
            if (now == _last) return;
            _last = now;
            _changed();
        }
    }
}
