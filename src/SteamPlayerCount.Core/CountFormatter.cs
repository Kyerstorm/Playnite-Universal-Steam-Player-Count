using System;
using System.Globalization;

namespace SteamPlayerCount.Core
{
    public static class CountFormatter
    {
        // 495050 as "495,050" (with the culture's own separator).
        public static string Full(int count, CultureInfo culture)
        {
            return Math.Max(count, 0).ToString("N0", culture);
        }

        // 495050 as "495K", 1234 as "1.2K", 1250000 as "1.2M". Below 1000 the number is shown as it is.
        public static string Compact(int count, CultureInfo culture)
        {
            count = Math.Max(count, 0);
            if (count < 1000)
            {
                return count.ToString("N0", culture);
            }

            return count < 1000000
                ? Scaled(count, 1000, "K", culture)
                : Scaled(count, 1000000, "M", culture);
        }

        private static string Scaled(int count, int unit, string suffix, CultureInfo culture)
        {
            // Rounded down, so 999,950 is "999K" and never "1000K".
            var tenths = (long)count * 10 / unit;
            var whole = tenths / 10;
            var tenth = tenths % 10;
            if (whole >= 100 || tenth == 0)
            {
                return whole.ToString(culture) + suffix;
            }

            return whole.ToString(culture) + culture.NumberFormat.NumberDecimalSeparator + tenth.ToString(culture) + suffix;
        }
    }
}
