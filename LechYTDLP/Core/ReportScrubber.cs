using System;
using System.Text.RegularExpressions;

namespace LechYTDLP.Core
{
    /// <summary>Removes links, folders, file names and the user name from text before it leaves the computer.</summary>
    public static class ReportScrubber
    {
        private const RegexOptions Options = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant;

        private static readonly Regex Url = new(@"https?://[^\s""<>]+", Options);

        private const string Root = @"(?:(?<![a-z])[a-z]:[\\/]|(?<![\w:\\])\\{2,4}[^\\\s])";

        // Source files of the app itself, as they appear in stack traces.
        private static readonly Regex SourceFile = new(Root + @"[^""\r\n]*?(?<file>[^\\/""\r\n]+\.cs:line \d+)", Options);

        // Names can contain spaces and apostrophes, so a path goes on until a closing quote or the end of the line.
        private static readonly Regex AnyPath = new(Root + @"(?:[^""'\r\n]|'(?=\w))*", Options);

        public static string Scrub(string? text, string? userName = null)
        {
            if (string.IsNullOrEmpty(text)) return string.Empty;

            text = Url.Replace(text, "<url>");
            text = SourceFile.Replace(text, @"<path>\${file}");
            text = AnyPath.Replace(text, "<path>");
            return string.IsNullOrWhiteSpace(userName)
                ? text
                : Regex.Replace(text, $@"(?<!\w){Regex.Escape(userName)}(?!\w)", "<user>", Options);
        }

        /// <summary>For program files in a report: hides the folder and keeps the file name.</summary>
        public static string? ScrubCodePath(string? path)
        {
            if (path == null || !AnyPath.IsMatch(path)) return path;
            return @"<path>\" + path[(path.LastIndexOfAny(['\\', '/']) + 1)..];
        }
    }
}
