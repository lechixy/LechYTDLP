using System.Text.RegularExpressions;

namespace LechYTDLP.Core
{
    /// <summary>Removes links and user folder names from text before it leaves the computer.</summary>
    public static class ReportScrubber
    {
        private const RegexOptions Options = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant;

        private static readonly Regex Url = new(@"https?://[^\s""<>]+", Options);

        // User names can contain spaces, so everything up to the next separator is part of the name.
        private static readonly Regex UserFolder = new(@"[a-z]:(?:\\{1,2}|/)users(?:\\{1,2}|/)[^\\/""\r\n]+", Options);

        public static string Scrub(string? text) =>
            string.IsNullOrEmpty(text)
                ? string.Empty
                : UserFolder.Replace(Url.Replace(text, "<url>"), "<user>");
    }
}
