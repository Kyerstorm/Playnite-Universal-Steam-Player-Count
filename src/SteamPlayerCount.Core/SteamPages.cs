using System.Globalization;

namespace SteamPlayerCount.Core
{
    // The page that clicking the count opens. Saved in the plugin settings as a number:
    // never renumber or reuse a value.
    public enum SteamPage
    {
        // The default, and what every version before this setting opened.
        SteamDbCharts = 0,
        SteamStore = 1,
    }

    public static class SteamPages
    {
        // Null when there is no Steam game to open. An unknown page opens the SteamDB charts.
        public static string Url(int appId, SteamPage page)
        {
            if (appId <= 0)
            {
                return null;
            }

            var format = page == SteamPage.SteamStore
                ? "https://store.steampowered.com/app/{0}/"
                : "https://steamdb.info/app/{0}/graphs/";
            return string.Format(CultureInfo.InvariantCulture, format, appId);
        }
    }
}
