using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace SteamPlayerCount.Core
{
    // A more forgiving key than GameNameNormalizer: accents, release years, edition
    // suffixes and roman numerals do not count as differences.
    public static class LooseNameNormalizer
    {
        private static readonly Regex YearInParentheses = new Regex(@"\(\s*(?:19|20)\d{2}\s*\)", RegexOptions.Compiled);

        // Longest first, so "game of the year edition" is tried before "game of the year".
        private static readonly string[][] EditionSuffixes = new[]
        {
            "game of the year edition",
            "digital deluxe edition",
            "game of the year",
            "definitive edition",
            "anniversary edition",
            "collectors edition",
            "legendary edition",
            "complete edition",
            "enhanced edition",
            "standard edition",
            "ultimate edition",
            "special edition",
            "premium edition",
            "digital edition",
            "deluxe edition",
            "gold edition",
            "goty edition",
            "directors cut",
            "goty",
        }.Select(s => s.Split(' ')).OrderByDescending(s => s.Length).ToArray();

        // Single letters (I, V, X) are left alone: they are too often not numbers.
        private static readonly Dictionary<string, string> RomanNumerals = new Dictionary<string, string>
        {
            { "ii", "2" }, { "iii", "3" }, { "iv", "4" }, { "vi", "6" }, { "vii", "7" }, { "viii", "8" },
            { "ix", "9" }, { "xi", "11" }, { "xii", "12" }, { "xiii", "13" }, { "xiv", "14" }, { "xv", "15" },
            { "xvi", "16" },
        };

        public static string Normalize(string name)
        {
            var tokens = Tokens(name);
            for (var i = 0; i < tokens.Count; i++)
            {
                string number;
                if (RomanNumerals.TryGetValue(tokens[i], out number))
                {
                    tokens[i] = number;
                }
            }

            return string.Concat(tokens);
        }

        // The name as a search term, without the parts Steam's own name is unlikely to have.
        public static string SearchTerm(string name)
        {
            return string.Join(" ", Tokens(name));
        }

        private static List<string> Tokens(string name)
        {
            var tokens = new List<string>();
            if (string.IsNullOrWhiteSpace(name))
            {
                return tokens;
            }

            var source = RemoveAccents(YearInParentheses.Replace(name, " ")).Replace("&", " and ").ToLowerInvariant();
            var builder = new StringBuilder();
            foreach (var c in source)
            {
                if (char.IsLetterOrDigit(c))
                {
                    builder.Append(c);
                }
                else if (c != '\'' && c != '’' && builder.Length > 0)
                {
                    // An apostrophe joins ("director's" is "directors"); anything else separates.
                    tokens.Add(builder.ToString());
                    builder.Clear();
                }
            }

            if (builder.Length > 0)
            {
                tokens.Add(builder.ToString());
            }

            while (RemoveEditionSuffix(tokens))
            {
            }

            return tokens;
        }

        private static bool RemoveEditionSuffix(List<string> tokens)
        {
            foreach (var suffix in EditionSuffixes)
            {
                // Something of the name has to remain.
                if (tokens.Count <= suffix.Length)
                {
                    continue;
                }

                var start = tokens.Count - suffix.Length;
                var same = true;
                for (var i = 0; i < suffix.Length && same; i++)
                {
                    same = tokens[start + i] == suffix[i];
                }

                if (same)
                {
                    tokens.RemoveRange(start, suffix.Length);
                    return true;
                }
            }

            return false;
        }

        private static string RemoveAccents(string text)
        {
            var decomposed = text.Normalize(NormalizationForm.FormD);
            var builder = new StringBuilder(decomposed.Length);
            foreach (var c in decomposed)
            {
                if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
                {
                    builder.Append(c);
                }
            }

            return builder.ToString().Normalize(NormalizationForm.FormC);
        }
    }
}
