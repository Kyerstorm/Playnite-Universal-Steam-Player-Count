using System.Collections.Generic;
using SteamPlayerCount.Core;
using Xunit;

namespace SteamPlayerCount.Tests
{
    public class NameMatcherTests
    {
        [Fact]
        public void An_exact_name_is_not_a_loose_match()
        {
            var candidates = new List<SteamCandidate>
            {
                new SteamCandidate(480490, "Prey", "app"),
                new SteamCandidate(3970, "Prey (2006)", "app"),
            };

            var match = NameMatcher.Find("Prey", candidates);

            Assert.Equal(480490, match.Candidate.AppId);
            Assert.False(match.IsLoose);
        }

        [Theory]
        [InlineData("Pokemon Quest", "Pokémon Quest")]
        [InlineData("Tomb Raider (2013)", "Tomb Raider")]
        [InlineData("Dishonored - Definitive Edition", "Dishonored")]
        [InlineData("Dishonored", "Dishonored - Definitive Edition")]
        [InlineData("Baldur's Gate 2", "Baldur's Gate II")]
        public void A_name_that_differs_only_loosely_is_a_loose_match(string gameName, string steamName)
        {
            var candidates = new List<SteamCandidate>
            {
                new SteamCandidate(7, steamName, "app"),
                new SteamCandidate(8, "Something Else", "app"),
            };

            var match = NameMatcher.Find(gameName, candidates);

            Assert.NotNull(match);
            Assert.Equal(7, match.Candidate.AppId);
            Assert.True(match.IsLoose);
        }

        [Fact]
        public void Two_apps_with_the_same_loose_name_are_ambiguous()
        {
            var candidates = new List<SteamCandidate>
            {
                new SteamCandidate(1, "Metro 2033 - Definitive Edition", "app"),
                new SteamCandidate(2, "Metro 2033 Complete Edition", "app"),
            };

            Assert.Null(NameMatcher.Find("Metro 2033", candidates));
        }

        [Fact]
        public void Two_apps_with_the_exact_name_are_not_settled_by_a_loose_match()
        {
            var candidates = new List<SteamCandidate>
            {
                new SteamCandidate(1, "Doom", "app"),
                new SteamCandidate(2, "DOOM", "app"),
            };

            Assert.Null(NameMatcher.Find("Doom", candidates));
        }

        [Fact]
        public void Loose_matching_ignores_candidates_that_are_not_apps()
        {
            var candidates = new List<SteamCandidate>
            {
                new SteamCandidate(5, "Dishonored - Definitive Edition", "bundle"),
                null,
            };

            Assert.Null(NameMatcher.Find("Dishonored", candidates));
        }

        [Fact]
        public void Tolerates_null_candidates_and_empty_names()
        {
            Assert.Null(NameMatcher.Find("Prey", null));
            Assert.Null(NameMatcher.Find("???", new List<SteamCandidate> { new SteamCandidate(1, "!!!", "app") }));
        }
    }
}
