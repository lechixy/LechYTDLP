using System;
using System.Collections.Generic;
using System.Linq;

namespace LechYTDLP.Core
{
    /// <summary>Finds links in pasted text and text files.</summary>
    public static class LinkList
    {
        /// <summary>Splits what the user typed. Entries don't have to be full links, because yt-dlp accepts more than that.</summary>
        public static string[] Split(string? text) => Words(text).Distinct().ToArray();

        private static string[] Words(string? text) =>
            (text ?? string.Empty).Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);

        /// <summary>Returns only the web links. Lines that start with # or ; are comments, as in yt-dlp's batch files.</summary>
        public static string[] Parse(string? text) => AllLinks(text).Distinct().ToArray();

        private static IEnumerable<string> AllLinks(string? text) =>
            (text ?? string.Empty)
                .Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Where(line => line[0] is not ('#' or ';'))
                .SelectMany(line => Words(line))
                .Where(IsLink);

        /// <summary>Counts the links in the new text that are repeated there or are already in the old text.</summary>
        public static int CountRepeats(string? oldText, string? newText)
        {
            var seen = Split(oldText).ToHashSet();
            return AllLinks(newText).Count(link => !seen.Add(link));
        }

        /// <summary>Adds the spaces that keep a pasted link apart from the text before and after it.</summary>
        public static string Separate(string before, string pasted, string after)
        {
            var words = Split(pasted);
            if (words.Length == 0) return pasted;
            if (before.Length > 0 && !char.IsWhiteSpace(before[^1]) && IsLink(words[0])) pasted = ' ' + pasted;
            if (IsLink(words[^1]) && IsLink(Split(after).FirstOrDefault()) && !char.IsWhiteSpace(after[0])) pasted += ' ';
            return pasted;
        }

        /// <summary>The link without the parts that are the same in most links.</summary>
        public static string ShortName(string link)
        {
            foreach (var start in (string[])["https://", "http://", "www."])
            {
                if (link.StartsWith(start, StringComparison.OrdinalIgnoreCase)) link = link[start.Length..];
            }
            return link;
        }

        /// <summary>A link with a quote is refused, because it could add its own options to the yt-dlp command.</summary>
        public static bool IsLink(string? text) =>
            text != null && !text.Contains('"') &&
            Uri.TryCreate(text, UriKind.Absolute, out var uri) &&
            (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);
    }
}
