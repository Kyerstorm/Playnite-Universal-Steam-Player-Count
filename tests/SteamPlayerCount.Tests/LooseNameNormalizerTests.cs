using SteamPlayerCount.Core;
using Xunit;

namespace SteamPlayerCount.Tests
{
    public class LooseNameNormalizerTests
    {
        [Theory]
        [InlineData("Pokémon", "pokemon")]
        [InlineData("Brütal Legend", "brutallegend")]
        [InlineData("Tomb Raider (2013)", "tombraider")]
        [InlineData("Prey ( 2017 )", "prey")]
        [InlineData("The Witcher 3: Wild Hunt - Game of the Year Edition", "thewitcher3wildhunt")]
        [InlineData("Batman: Arkham City GOTY", "batmanarkhamcity")]
        [InlineData("Deus Ex: Human Revolution - Director's Cut", "deusexhumanrevolution")]
        [InlineData("Deus Ex: Human Revolution – Director’s Cut", "deusexhumanrevolution")]
        [InlineData("Dishonored - Definitive Edition", "dishonored")]
        [InlineData("Game: Deluxe Edition - Gold Edition", "game")]
        [InlineData("Baldur's Gate II", "baldursgate2")]
        [InlineData("Final Fantasy XIV Online", "finalfantasy14online")]
        [InlineData("Ori & the Blind Forest", "oriandtheblindforest")]
        public void Normalize_ignores_accents_years_editions_and_roman_numerals(string input, string expected)
        {
            Assert.Equal(expected, LooseNameNormalizer.Normalize(input));
        }

        [Theory]
        [InlineData("Mega Man X", "megamanx")]
        [InlineData("Grand Theft Auto V", "grandtheftautov")]
        [InlineData("Area 2013", "area2013")]
        [InlineData("BioShock Remastered", "bioshockremastered")]
        public void Normalize_leaves_single_letter_numerals_bare_years_and_remasters_alone(string input, string expected)
        {
            Assert.Equal(expected, LooseNameNormalizer.Normalize(input));
        }

        [Theory]
        [InlineData("Definitive Edition")]
        [InlineData("GOTY")]
        public void An_edition_suffix_is_kept_when_it_is_the_whole_name(string input)
        {
            Assert.NotEqual(string.Empty, LooseNameNormalizer.Normalize(input));
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("???")]
        public void Normalize_returns_empty_when_nothing_comparable_remains(string input)
        {
            Assert.Equal(string.Empty, LooseNameNormalizer.Normalize(input));
        }

        [Theory]
        [InlineData("Tomb Raider (2013)", "tomb raider")]
        [InlineData("The Witcher 3: Wild Hunt - Game of the Year Edition", "the witcher 3 wild hunt")]
        [InlineData("Baldur's Gate II", "baldurs gate ii")]
        public void SearchTerm_keeps_the_words_and_drops_years_and_editions(string input, string expected)
        {
            Assert.Equal(expected, LooseNameNormalizer.SearchTerm(input));
        }
    }
}
