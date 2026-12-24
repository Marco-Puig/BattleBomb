using System.Collections.Generic;
using System.IO;

namespace BattleBomb.Platform
{
    /// <summary>No disk: tests, and any dry run that must leave nothing behind.</summary>
    public sealed class MemorySaveStore : ISaveStore
    {
        private readonly Dictionary<string, string> _blobs = new Dictionary<string, string>();
        private readonly Dictionary<string, string> _previous = new Dictionary<string, string>();

        /// <summary>It refuses every read and write, as a disk another program holds does.</summary>
        public bool IsHeld { get; set; }

        public bool Exists(string name) => _blobs.ContainsKey(Normalise(name));

        public bool TryRead(string name, out string text) => Blobs.TryGetValue(Normalise(name), out text);

        public bool TryReadPrevious(string name, out string text) => _previous.TryGetValue(Normalise(name), out text);

        public void Write(string name, string text)
        {
            if (Blobs.TryGetValue(Normalise(name), out string before))
            {
                _previous[Normalise(name)] = before;
            }

            _blobs[Normalise(name)] = text ?? string.Empty;
        }

        public void Delete(string name) => _blobs.Remove(Normalise(name));

        public IReadOnlyList<string> Names() => new List<string>(_blobs.Keys);

        private Dictionary<string, string> Blobs => IsHeld ? throw new IOException("held") : _blobs;

        /// <summary>A null or empty name is "local" (the <see cref="ISaveStore"/> contract) —
        /// matches <see cref="FileSaveStore"/> rather than silently discarding the call.</summary>
        private static string Normalise(string name) => string.IsNullOrEmpty(name) ? "local" : name;
    }
}
