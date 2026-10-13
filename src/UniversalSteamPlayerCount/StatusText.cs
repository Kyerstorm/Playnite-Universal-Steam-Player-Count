using System.Globalization;
using Playnite.SDK;
using SteamPlayerCount.Core;

namespace UniversalSteamPlayerCount
{
    // One sentence for the user about a result: the count, or why there is none.
    public static class StatusText
    {
        public static string For(IResourceProvider resources, PlayerCountResult result)
        {
            switch (result.Status)
            {
                case PlayerCountStatus.Available:
                    return string.Format(
                        resources.GetString("LOCSteamPlayerCountTopPanelTitle"),
                        CountFormatter.Full(result.PlayerCount, CultureInfo.CurrentCulture),
                        result.SteamName);
                case PlayerCountStatus.Loading:
                    return resources.GetString("LOCSteamPlayerCountStatusLoading");
                case PlayerCountStatus.NoMatch:
                    return resources.GetString("LOCSteamPlayerCountStatusNoMatch");
                case PlayerCountStatus.NoData:
                    return resources.GetString("LOCSteamPlayerCountStatusNoData");
                case PlayerCountStatus.Unavailable:
                    return resources.GetString("LOCSteamPlayerCountStatusUnavailable");
                default:
                    return string.Empty;
            }
        }
    }
}
