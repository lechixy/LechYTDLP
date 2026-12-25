using System.IO;
using System.Text.RegularExpressions;

namespace LechYTDLP.Core
{
    /// <summary>
    /// yt-dlp runs in a temporary folder, so a relative -o in the custom parameters would hide the file there.
    /// </summary>
    public static class OutputFolderArg
    {
        private static readonly Regex Output = new(@"(?:^|\s)(?:-o|--output)(?:\s+|=)[""']?(?<path>[^""'\s]+)");

        /// <summary>Forward slashes, because a backslash before the closing quote would escape it.</summary>
        public static string? Build(string? customParams, string downloadPath)
        {
            var match = Output.Match(customParams ?? string.Empty);
            return match.Success && !Path.IsPathRooted(match.Groups["path"].Value)
                ? $"-P \"{downloadPath.Replace('\\', '/')}\""
                : null;
        }
    }
}
