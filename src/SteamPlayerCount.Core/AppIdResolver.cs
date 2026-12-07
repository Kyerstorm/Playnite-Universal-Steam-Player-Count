using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;

namespace SteamPlayerCount.Core
{
    public enum ResolveStatus
    {
        Resolved,
        NoMatch,
        Failed,
        RateLimited,
    }

    public sealed class ResolveResult
    {
        public static readonly ResolveResult NoMatch = new ResolveResult(ResolveStatus.NoMatch, 0, null);
        public static readonly ResolveResult Failed = new ResolveResult(ResolveStatus.Failed, 0, null);
        public static readonly ResolveResult RateLimited = new ResolveResult(ResolveStatus.RateLimited, 0, null);

        private ResolveResult(ResolveStatus status, int appId, string steamName)
        {
            Status = status;
            AppId = appId;
            SteamName = steamName;
        }

        public ResolveStatus Status { get; }
        public int AppId { get; }
        public string SteamName { get; }

        public static ResolveResult Resolved(int appId, string steamName)
        {
            return new ResolveResult(ResolveStatus.Resolved, appId, steamName);
        }
    }

    public sealed class AppIdResolver
    {
        public static readonly Guid SteamLibraryPluginId = new Guid("cb91dfc9-b977-43bf-8e70-55f46e410fab");
        public static readonly TimeSpan NotFoundRetryAfter = TimeSpan.FromDays(30);

        // Raise when name matching finds more than before, so saved "not found" results are tried again.
        // 2: loose name matching. 3: the search uses the user's store region instead of always the US.
        public const int MatcherVersion = 3;

        private static readonly Regex SteamLinkRegex = new Regex(
            @"https?://(?:store\.steampowered|steamcommunity)\.com/app/(\d+)",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

        private readonly MatchStore store;
        private readonly ISteamSearch search;
        private readonly IClock clock;
        private readonly Func<bool> nonSteamMatchingEnabled;
        private readonly object sync = new object();
        private readonly Dictionary<Guid, Task<ResolveResult>> inFlight = new Dictionary<Guid, Task<ResolveResult>>();

        public AppIdResolver(MatchStore store, ISteamSearch search, IClock clock, Func<bool> nonSteamMatchingEnabled)
        {
            this.store = store ?? throw new ArgumentNullException(nameof(store));
            this.search = search ?? throw new ArgumentNullException(nameof(search));
            this.clock = clock ?? throw new ArgumentNullException(nameof(clock));
            this.nonSteamMatchingEnabled = nonSteamMatchingEnabled ?? throw new ArgumentNullException(nameof(nonSteamMatchingEnabled));
        }

        public bool NeedsSearch(GameInfo game)
        {
            ResolveResult ignored;
            return game != null && !TryResolveLocal(game, out ignored);
        }

        public async Task<ResolveResult> ResolveAsync(GameInfo game, CancellationToken ct)
        {
            if (game == null)
            {
                return ResolveResult.NoMatch;
            }

            ResolveResult local;
            if (TryResolveLocal(game, out local))
            {
                return local;
            }

            // One search per game at a time: the top panel and a theme element ask for the same game together.
            // The caller's token stops the caller waiting; the search itself finishes and stores its result.
            ct.ThrowIfCancellationRequested();
            return await PlayerCountService.WaitWithCancellation(GetOrStartSearch(game), ct).ConfigureAwait(false);
        }

        private Task<ResolveResult> GetOrStartSearch(GameInfo game)
        {
            lock (sync)
            {
                Task<ResolveResult> running;
                if (!inFlight.TryGetValue(game.Id, out running))
                {
                    running = Task.Run(() => SearchAndStoreAsync(game));
                    inFlight[game.Id] = running;
                }

                return running;
            }
        }

        private async Task<ResolveResult> SearchAndStoreAsync(GameInfo game)
        {
            try
            {
                return await SearchAndStoreCoreAsync(game).ConfigureAwait(false);
            }
            finally
            {
                lock (sync)
                {
                    inFlight.Remove(game.Id);
                }
            }
        }

        private async Task<ResolveResult> SearchAndStoreCoreAsync(GameInfo game)
        {
            var outcome = await search.SearchAsync(game.Name, CancellationToken.None).ConfigureAwait(false);
            if (outcome.Status == SearchStatus.Success && NameMatcher.Find(game.Name, outcome.Candidates) == null)
            {
                // "Tomb Raider (2013)" or "... Game of the Year Edition" can find nothing under the full name.
                var simpler = LooseNameNormalizer.SearchTerm(game.Name);
                if (GameNameNormalizer.Normalize(simpler) != GameNameNormalizer.Normalize(game.Name))
                {
                    var first = outcome.Candidates;
                    outcome = await search.SearchAsync(simpler, CancellationToken.None).ConfigureAwait(false);
                    if (outcome.Status == SearchStatus.Success)
                    {
                        outcome = SearchOutcome.Success(first.Concat(outcome.Candidates));
                    }
                }
            }

            if (outcome.Status == SearchStatus.RateLimited)
            {
                return ResolveResult.RateLimited;
            }

            if (outcome.Status != SearchStatus.Success)
            {
                return ResolveResult.Failed;
            }

            // The user may have chosen by hand while the search was running.
            MatchEntry current;
            ResolveResult manual;
            if (store.TryGet(game.Id, out current) && TryResolveManual(current, out manual))
            {
                return manual;
            }

            var match = NameMatcher.Find(game.Name, outcome.Candidates);
            store.Set(game.Id, new MatchEntry
            {
                AppId = match == null ? (int?)null : match.Candidate.AppId,
                SteamName = match == null ? null : match.Candidate.Name,
                Source = match == null
                    ? MatchSource.NotFound
                    : match.IsLoose ? MatchSource.LooseNameSearch : MatchSource.NameSearch,
                CheckedUtc = clock.UtcNow,
                MatcherVersion = MatcherVersion,
            });

            return match == null
                ? ResolveResult.NoMatch
                : ResolveResult.Resolved(match.Candidate.AppId, match.Candidate.Name);
        }

        private static bool TryResolveManual(MatchEntry entry, out ResolveResult result)
        {
            if (entry.Source == MatchSource.Manual && entry.AppId.HasValue)
            {
                result = ResolveResult.Resolved(entry.AppId.Value, entry.SteamName);
                return true;
            }

            if (entry.Source == MatchSource.ManualExcluded)
            {
                result = ResolveResult.NoMatch;
                return true;
            }

            result = null;
            return false;
        }

        // How the game is matched right now, from what is saved and what the game itself says.
        // Never asks Steam.
        public MatchState Describe(GameInfo game)
        {
            if (game == null)
            {
                throw new ArgumentNullException(nameof(game));
            }

            MatchEntry entry;
            var hasEntry = store.TryGet(game.Id, out entry);

            // 1. Manual choice.
            if (hasEntry && entry.Source == MatchSource.Manual && entry.AppId.HasValue)
            {
                return new MatchState(MatchKind.Manual, entry.AppId.Value, entry.SteamName);
            }

            if (hasEntry && entry.Source == MatchSource.ManualExcluded)
            {
                return new MatchState(MatchKind.Excluded);
            }

            // 2. Steam library game.
            int appId;
            if (game.LibraryPluginId == SteamLibraryPluginId && TryParseAppId(game.LibraryGameId, out appId))
            {
                return new MatchState(MatchKind.SteamLibrary, appId, game.Name);
            }

            if (!nonSteamMatchingEnabled())
            {
                return new MatchState(MatchKind.Disabled);
            }

            // 3. Steam link in the game's links.
            if (TryGetLinkAppId(game.LinkUrls, out appId))
            {
                return new MatchState(MatchKind.SteamLink, appId, game.Name);
            }

            // 4. Saved search result.
            if (hasEntry && entry.Source == MatchSource.NameSearch && entry.AppId.HasValue)
            {
                return new MatchState(MatchKind.NameSearch, entry.AppId.Value, entry.SteamName);
            }

            if (hasEntry && entry.Source == MatchSource.LooseNameSearch && entry.AppId.HasValue)
            {
                return new MatchState(MatchKind.LooseNameSearch, entry.AppId.Value, entry.SteamName);
            }

            // A miss from an older, stricter matcher is worth one more search.
            if (hasEntry &&
                entry.Source == MatchSource.NotFound &&
                entry.MatcherVersion >= MatcherVersion &&
                clock.UtcNow - entry.CheckedUtc < NotFoundRetryAfter)
            {
                return new MatchState(MatchKind.NotFound);
            }

            // A name with nothing comparable can never match, so do not search for it.
            if (GameNameNormalizer.Normalize(game.Name).Length == 0)
            {
                return new MatchState(MatchKind.NotFound);
            }

            // 5. Needs a search.
            return new MatchState(MatchKind.NotSearched);
        }

        private bool TryResolveLocal(GameInfo game, out ResolveResult result)
        {
            var state = Describe(game);
            if (state.Kind == MatchKind.NotSearched)
            {
                result = null;
                return false;
            }

            result = state.AppId > 0 ? ResolveResult.Resolved(state.AppId, state.SteamName) : ResolveResult.NoMatch;
            return true;
        }

        private static bool TryGetLinkAppId(IReadOnlyList<string> urls, out int appId)
        {
            foreach (var url in urls)
            {
                if (string.IsNullOrEmpty(url))
                {
                    continue;
                }

                var match = SteamLinkRegex.Match(url);
                if (match.Success && TryParseAppId(match.Groups[1].Value, out appId))
                {
                    return true;
                }
            }

            appId = 0;
            return false;
        }

        private static bool TryParseAppId(string text, out int appId)
        {
            return int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out appId) && appId > 0;
        }
    }
}
