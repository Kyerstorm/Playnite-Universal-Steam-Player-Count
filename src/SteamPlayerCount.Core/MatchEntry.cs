using System;

namespace SteamPlayerCount.Core
{
    // Persisted to matches.json. Never renumber or reuse a value.
    public enum MatchSource
    {
        Manual = 1,
        NameSearch = 2,
        NotFound = 3,
        ManualExcluded = 4,
        // Found by name, but only after ignoring accents, editions, years or roman numerals.
        LooseNameSearch = 5,
    }

    public sealed class MatchEntry
    {
        public int? AppId { get; set; }
        public string SteamName { get; set; }
        public MatchSource Source { get; set; }
        public DateTime CheckedUtc { get; set; }

        // AppIdResolver.MatcherVersion when the search ran; 0 for entries saved before it existed.
        public int MatcherVersion { get; set; }
    }
}
