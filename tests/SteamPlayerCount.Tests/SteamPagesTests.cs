using SteamPlayerCount.Core;
using Xunit;

namespace SteamPlayerCount.Tests
{
    public class SteamPagesTests
    {
        [Fact]
        public void SteamDb_charts_is_the_default_page()
        {
            Assert.Equal(SteamPage.SteamDbCharts, default(SteamPage));
        }

        [Theory]
        [InlineData(SteamPage.SteamDbCharts, "https://steamdb.info/app/570/graphs/")]
        [InlineData(SteamPage.SteamStore, "https://store.steampowered.com/app/570/")]
        public void Each_page_has_its_url(SteamPage page, string expected)
        {
            Assert.Equal(expected, SteamPages.Url(570, page));
        }

        // A value from a hand-edited or newer settings file must still open something sensible.
        [Fact]
        public void An_unknown_page_opens_the_steamdb_charts()
        {
            Assert.Equal("https://steamdb.info/app/570/graphs/", SteamPages.Url(570, (SteamPage)99));
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        public void There_is_no_url_without_an_app_id(int appId)
        {
            Assert.Null(SteamPages.Url(appId, SteamPage.SteamStore));
        }
    }
}
