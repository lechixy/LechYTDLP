using System;
using System.Linq;

namespace LechYTDLP.Core
{
    /// <summary>Makes yt-dlp write where the finished file is.</summary>
    public static class FinalPathArg
    {
        /// <summary>
        /// The path is written after all processing. Earlier it can still have the extension of the
        /// original file, for example .webm for a video that becomes an .mp3.
        /// </summary>
        public static string Build(string targetFile) => $"--print-to-file \"after_move:filepath\" \"{targetFile}\"";

        /// <summary>Returns the last path in the file that yt-dlp wrote, or null if there is none.</summary>
        public static string? Parse(string? content) =>
            content?.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).LastOrDefault();
    }
}
