using System;
using System.Diagnostics;
using Playnite.SDK;
using SteamPlayerCount.Core;

namespace UniversalSteamPlayerCount
{
    public static class SteamLinks
    {
        // Opens the page the user chose in the settings, in the default browser.
        public static void Open(int appId, SteamPage page, ILogger logger)
        {
            var url = SteamPages.Url(appId, page);
            if (url == null)
            {
                return;
            }

            try
            {
                Process.Start(url);
            }
            catch (Exception e)
            {
                logger.Error(e, "Could not open " + url);
            }
        }
    }
}
