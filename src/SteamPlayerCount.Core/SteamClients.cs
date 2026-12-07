using System;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;

namespace SteamPlayerCount.Core
{
    public sealed class SteamPlayerCountsClient : ISteamPlayerCounts
    {
        private const string UrlFormat = "https://api.steampowered.com/ISteamUserStats/GetNumberOfCurrentPlayers/v1/?appid={0}";

        private readonly SteamHttp http;

        public SteamPlayerCountsClient(SteamHttp http)
        {
            this.http = http ?? throw new ArgumentNullException(nameof(http));
        }

        public async Task<CountOutcome> GetAsync(int appId, CancellationToken ct)
        {
            var url = string.Format(CultureInfo.InvariantCulture, UrlFormat, appId);
            var result = await http.GetAsync(url, ct).ConfigureAwait(false);
            return SteamResponseParser.ParsePlayerCount(result.StatusCode, result.Body);
        }
    }

    public sealed class SteamStoreSearchClient : ISteamSearch
    {
        // English names whatever the region: see SteamRegion.
        private const string UrlFormat = "https://store.steampowered.com/api/storesearch/?term={0}&cc={1}&l=english";

        private readonly SteamHttp http;
        private readonly MinIntervalGate gate;
        private readonly string countryCode;

        public SteamStoreSearchClient(SteamHttp http, MinIntervalGate gate, string countryCode = SteamRegion.Fallback)
        {
            this.http = http ?? throw new ArgumentNullException(nameof(http));
            this.gate = gate ?? throw new ArgumentNullException(nameof(gate));
            this.countryCode = SteamRegion.CountryCode(countryCode);
        }

        public async Task<SearchOutcome> SearchAsync(string term, CancellationToken ct)
        {
            if (string.IsNullOrWhiteSpace(term))
            {
                return SearchOutcome.Success(null);
            }

            await gate.WaitAsync(ct).ConfigureAwait(false);
            var url = string.Format(CultureInfo.InvariantCulture, UrlFormat, Uri.EscapeDataString(term), countryCode);
            var result = await http.GetAsync(url, ct).ConfigureAwait(false);
            return SteamResponseParser.ParseSearch(result.StatusCode, result.Body);
        }
    }
}
