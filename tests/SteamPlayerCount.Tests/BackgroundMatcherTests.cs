using System.Linq;
using System.Threading.Tasks;
using SteamPlayerCount.Core;
using Xunit;

namespace SteamPlayerCount.Tests
{
    public class BackgroundMatcherTests
    {
        private readonly MatchStore store = new MatchStore();
        private readonly FakeSearch search = new FakeSearch();
        private readonly FakeClock clock = new FakeClock();
        private bool nonSteamEnabled = true;

        private BackgroundMatcher Matcher()
        {
            return new BackgroundMatcher(new AppIdResolver(store, search, clock, () => nonSteamEnabled));
        }

        private static GameInfo[] GogGames(int count)
        {
            return Enumerable.Range(1, count).Select(i => Games.Gog("Game " + i)).ToArray();
        }

        [Fact]
        public async Task Queued_games_are_searched_and_their_matches_stored()
        {
            search.Handler = term => SearchOutcome.Success(new[] { new SteamCandidate(480490, "Prey", "app") });
            var prey = Games.Gog("Prey");
            var other = Games.Gog("Obscure");
            var matcher = Matcher();

            matcher.Enqueue(new[] { prey, other });
            await matcher.Idle;

            Assert.Equal(2, search.Calls);
            MatchEntry saved;
            Assert.True(store.TryGet(prey.Id, out saved));
            Assert.Equal(480490, saved.AppId);
            Assert.True(store.TryGet(other.Id, out saved));
            Assert.Equal(MatchSource.NotFound, saved.Source);
        }

        [Fact]
        public async Task Games_that_need_no_search_are_skipped()
        {
            var matcher = Matcher();

            matcher.Enqueue(new[]
            {
                Games.Steam("570"),
                Games.Gog("Prey", "https://store.steampowered.com/app/480490/"),
                null,
            });
            await matcher.Idle;

            Assert.Equal(0, search.Calls);
            Assert.Empty(store.Snapshot());
        }

        [Fact]
        public async Task Nothing_is_searched_when_non_steam_matching_is_disabled()
        {
            nonSteamEnabled = false;
            var matcher = Matcher();

            matcher.Enqueue(GogGames(3));
            await matcher.Idle;

            Assert.Equal(0, search.Calls);
        }

        [Fact]
        public async Task A_rate_limit_drops_the_rest_of_the_queue()
        {
            search.Handler = term => SearchOutcome.RateLimited();
            var matcher = Matcher();

            matcher.Enqueue(GogGames(5));
            await matcher.Idle;

            Assert.Equal(1, search.Calls);
        }

        [Fact]
        public async Task Three_failures_in_a_row_drop_the_rest_of_the_queue()
        {
            search.Handler = term => SearchOutcome.Failed();
            var matcher = Matcher();

            matcher.Enqueue(GogGames(6));
            await matcher.Idle;

            Assert.Equal(BackgroundMatcher.MaxConsecutiveFailures, search.Calls);
        }

        [Fact]
        public async Task A_success_between_failures_keeps_the_queue_going()
        {
            search.Handler = term => term == "Game 3" ? SearchOutcome.Success(null) : SearchOutcome.Failed();
            var matcher = Matcher();

            matcher.Enqueue(GogGames(5));
            await matcher.Idle;

            Assert.Equal(5, search.Calls);
        }

        [Fact]
        public async Task Games_queued_after_the_queue_ran_dry_are_searched_too()
        {
            var matcher = Matcher();

            matcher.Enqueue(GogGames(2));
            await matcher.Idle;
            matcher.Enqueue(new[] { Games.Gog("Later") });
            await matcher.Idle;

            Assert.Equal(3, search.Calls);
        }

        [Fact]
        public async Task Games_queued_while_another_is_being_searched_are_searched_too()
        {
            var gate = new TaskCompletionSource<bool>();
            search.Gate = gate.Task;
            var matcher = Matcher();

            matcher.Enqueue(new[] { Games.Gog("First") });
            matcher.Enqueue(new[] { Games.Gog("Second") });
            gate.SetResult(true);
            await matcher.Idle;

            Assert.Equal(2, search.Calls);
        }

        [Fact]
        public async Task Nothing_is_searched_after_Stop()
        {
            var matcher = Matcher();

            matcher.Stop();
            matcher.Enqueue(GogGames(3));
            await matcher.Idle;

            Assert.Equal(0, search.Calls);
        }
    }
}
