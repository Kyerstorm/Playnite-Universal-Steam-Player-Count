using System;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Text;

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

        // Windows' "Country or region" (the home location). RegionInfo.CurrentRegion is not used
        // first: it follows the regional format (and the thread culture), so someone in Germany
        // with English (US) formats would get the US store.
        public static string Current()
        {
            var home = HomeLocation();
            if (home != null)
            {
                return CountryCode(home);
            }

            try
            {
                return CountryCode(RegionInfo.CurrentRegion.TwoLetterISORegionName);
            }
            catch (Exception)
            {
                return Fallback;
            }
        }

        private const int GeoClassNation = 16;
        private const int GeoIso2 = 4;
        private const int GeoIdNotAvailable = -1;

        [DllImport("kernel32.dll")]
        private static extern int GetUserGeoID(int geoClass);

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
        private static extern int GetGeoInfo(int location, int geoType, StringBuilder geoData, int dataLength, int langId);

        // Null when Windows has no home location or the call is not available.
        private static string HomeLocation()
        {
            try
            {
                var geoId = GetUserGeoID(GeoClassNation);
                if (geoId == GeoIdNotAvailable)
                {
                    return null;
                }

                var buffer = new StringBuilder(8);
                var length = GetGeoInfo(geoId, GeoIso2, buffer, buffer.Capacity, 0);
                return length > 0 ? buffer.ToString() : null;
            }
            catch (Exception)
            {
                return null;
            }
        }

        private static bool IsAsciiLetter(char c)
        {
            return (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z');
        }
    }
}
