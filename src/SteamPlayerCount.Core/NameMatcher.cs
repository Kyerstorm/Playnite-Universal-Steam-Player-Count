using System.Collections.Generic;
using System.Linq;

namespace SteamPlayerCount.Core
{
    public sealed class NameMatch
    {
        public NameMatch(SteamCandidate candidate, bool isLoose)
        {
            Candidate = candidate;
            IsLoose = isLoose;
        }

        public SteamCandidate Candidate { get; }

        // True when the names only agree after accents, editions, years and roman numerals are ignored.
        public bool IsLoose { get; }
    }

    // Exact name first; the looser comparison only when no Steam game has the exact name.
    public static class NameMatcher
    {
        public static NameMatch Find(string gameName, IEnumerable<SteamCandidate> candidates)
        {
            var apps = candidates == null
                ? new List<SteamCandidate>()
                : candidates.Where(StrictNameMatcher.IsApp).ToList();

            var strict = StrictNameMatcher.FindMatch(gameName, apps);
            if (strict != null)
            {
                return new NameMatch(strict, false);
            }

            // Several Steam games have exactly this name. A looser comparison cannot tell them apart.
            if (apps.Any(c => StrictNameMatcher.IsSameName(gameName, c)))
            {
                return null;
            }

            var wanted = LooseNameNormalizer.Normalize(gameName);
            if (wanted.Length == 0)
            {
                return null;
            }

            SteamCandidate found = null;
            foreach (var candidate in apps)
            {
                if (LooseNameNormalizer.Normalize(candidate.Name) != wanted)
                {
                    continue;
                }

                if (found != null && found.AppId != candidate.AppId)
                {
                    return null;
                }

                found = found ?? candidate;
            }

            return found == null ? null : new NameMatch(found, true);
        }
    }
}
