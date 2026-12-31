using System;
using System.Globalization;
using System.Linq;

namespace LechYTDLP.Core
{
    public static class HistorySearch
    {
        /// <summary>True if every word of the search is in one of the texts. Case and accents don't matter.</summary>
        public static bool Matches(string? search, params string?[] texts) =>
            (search ?? string.Empty)
                .Split(' ', StringSplitOptions.RemoveEmptyEntries)
                .All(word => texts.Any(text => text != null && Contains(text, word)));

        private static bool Contains(string text, string word) =>
            CultureInfo.InvariantCulture.CompareInfo.IndexOf(Simplify(text), Simplify(word), CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace) >= 0;

        // The Turkish dotless i is its own letter, not an i with an accent.
        private static string Simplify(string text) => text.Replace('ı', 'i');
    }
}
