using System.Globalization;
using SteamPlayerCount.Core;
using Xunit;

namespace SteamPlayerCount.Tests
{
    public class CountFormatterTests
    {
        private static readonly CultureInfo English = CultureInfo.GetCultureInfo("en-US");
        private static readonly CultureInfo German = CultureInfo.GetCultureInfo("de-DE");

        [Theory]
        [InlineData(0, "0")]
        [InlineData(999, "999")]
        [InlineData(495050, "495,050")]
        [InlineData(-5, "0")]
        public void Full_uses_the_thousands_separator(int count, string expected)
        {
            Assert.Equal(expected, CountFormatter.Full(count, English));
        }

        [Theory]
        [InlineData(0, "0")]
        [InlineData(999, "999")]
        [InlineData(1000, "1K")]
        [InlineData(1234, "1.2K")]
        [InlineData(1999, "1.9K")]
        [InlineData(49560, "49.5K")]
        [InlineData(100000, "100K")]
        [InlineData(495050, "495K")]
        [InlineData(999999, "999K")]
        [InlineData(1000000, "1M")]
        [InlineData(1250000, "1.2M")]
        [InlineData(12345678, "12.3M")]
        [InlineData(int.MaxValue, "2147M")]
        [InlineData(-5, "0")]
        public void Compact_shortens_thousands_and_millions_rounding_down(int count, string expected)
        {
            Assert.Equal(expected, CountFormatter.Compact(count, English));
        }

        [Fact]
        public void Both_forms_follow_the_culture()
        {
            Assert.Equal("495.050", CountFormatter.Full(495050, German));
            Assert.Equal("1,2K", CountFormatter.Compact(1234, German));
        }
    }
}
