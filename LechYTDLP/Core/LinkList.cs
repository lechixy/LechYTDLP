using System;
using System.Collections.Generic;
using System.Linq;

namespace LechYTDLP.Core
{
    /// <summary>Finds links in pasted text and text files.</summary>
    public static class LinkList
    {
        /// <summary>Splits what the user typed. Entries don't have to be full links, because yt-dlp accepts more than that.</summary>
        public static string[] Split(string? text) =>
            (text ?? string.Empty).Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).Distinct().ToArray();

        /// <summary>Returns only the web links. Lines that start with # or ; are comments, as in yt-dlp's batch files.</summary>
        public static string[] Parse(string? text) =>
            (text ?? string.Empty)
                .Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Where(line => line[0] is not ('#' or ';'))
                .SelectMany(line => Split(line))
                .Where(IsLink)
                .Distinct()
                .ToArray();

        /// <summary>A link with a quote is refused, because it could add its own options to the yt-dlp command.</summary>
        public static bool IsLink(string? text) =>
            text != null && !text.Contains('"') &&
            Uri.TryCreate(text, UriKind.Absolute, out var uri) &&
            (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);
    }
}
