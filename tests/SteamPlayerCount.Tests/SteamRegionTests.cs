using SteamPlayerCount.Core;
using Xunit;

namespace SteamPlayerCount.Tests
{
    public class SteamRegionTests
    {
        [Theory]
        [InlineData("DE", "de")]
        [InlineData("jp", "jp")]
        [InlineData(" GB ", "gb")]
        public void A_two_letter_region_is_used_in_lower_case(string region, string expected)
        {
            Assert.Equal(expected, SteamRegion.CountryCode(region));
        }

        // Steam returns no results at all for an empty cc, so anything unusable falls back to the US store.
        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        [InlineData("029")]
        [InlineData("USA")]
        [InlineData("d1")]
        [InlineData("dé")]
        public void An_unusable_region_falls_back_to_the_us_store(string region)
        {
            Assert.Equal(SteamRegion.Fallback, SteamRegion.CountryCode(region));
        }
    }
}
