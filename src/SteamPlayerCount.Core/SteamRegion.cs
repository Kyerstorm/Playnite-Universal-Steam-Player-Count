using System;
using System.Globalization;

namespace SteamPlayerCount.Core
{
    // The Steam store country ("cc") to search. Only the country is localized: the language stays
    // English, because Steam translates names (Japanese, Chinese...) and the names would no longer
    // match the titles in the user's library.
    public static class SteamRegion
    {
        public const string Fallback = "us";

        // A two-letter region code, lower case; anything else is the US store. Steam returns no
        // results for an empty cc, so this never returns one.
        public static string CountryCode(string region)
        {
            var code = (region ?? string.Empty).Trim();
            if (code.Length != 2 || !IsAsciiLetter(code[0]) || !IsAsciiLetter(code[1]))
            {
                return Fallback;
            }

            return code.ToLowerInvariant();
        }

        // The country set in Windows' region settings.
        public static string Current()
        {
            try
            {
                return CountryCode(RegionInfo.CurrentRegion.TwoLetterISORegionName);
            }
            catch (Exception)
            {
                return Fallback;
            }
        }

        private static bool IsAsciiLetter(char c)
        {
            return (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z');
        }
    }
}
