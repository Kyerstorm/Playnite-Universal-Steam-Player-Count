using System;
using System.Collections.Generic;

namespace SteamPlayerCount.Core
{
    public static class StrictNameMatcher
    {
        public const string AppType = "app";

        public static bool IsApp(SteamCandidate candidate)
        {
            return candidate != null && string.Equals(candidate.Type, AppType, StringComparison.OrdinalIgnoreCase);
        }

        public static bool IsSameName(string gameName, SteamCandidate candidate)
        {
            var wanted = GameNameNormalizer.Normalize(gameName);
            return wanted.Length != 0 && candidate != null && GameNameNormalizer.Normalize(candidate.Name) == wanted;
        }

        public static SteamCandidate FindMatch(string gameName, IEnumerable<SteamCandidate> candidates)
        {
            var wanted = GameNameNormalizer.Normalize(gameName);
            if (wanted.Length == 0 || candidates == null)
            {
                return null;
            }

            SteamCandidate found = null;
            foreach (var candidate in candidates)
            {
                if (!IsApp(candidate) || GameNameNormalizer.Normalize(candidate.Name) != wanted)
                {
                    continue;
                }

                if (found != null && found.AppId != candidate.AppId)
                {
                    return null;
                }

                found = found ?? candidate;
            }

            return found;
        }
    }
}
