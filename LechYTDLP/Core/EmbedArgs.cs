using System.Linq;
using System.Text.RegularExpressions;

namespace LechYTDLP.Core
{
    /// <summary>yt-dlp options that put the cover art and subtitles into the downloaded file.</summary>
    public static class EmbedArgs
    {
        /// <summary>
        /// WebM can't hold a cover, and yt-dlp needs ffprobe for MKV, which the app doesn't include.
        /// So video goes into MP4 and WebM audio into Opus. Both only repack the file, without quality loss.
        /// </summary>
        public static string Thumbnail(bool audioOnly) => audioOnly
            ? "--embed-thumbnail --remux-video \"webm>opus\""
            : "--embed-thumbnail --merge-output-format mp4 --remux-video \"webm>mp4\"";

        /// <summary>Turns "en, tr" into yt-dlp's pattern, which also matches variants such as en-US.</summary>
        public static string Subtitles(string? languages)
        {
            var codes = (languages ?? string.Empty)
                .Split([',', ';', ' '], System.StringSplitOptions.RemoveEmptyEntries)
                .Where(code => Regex.IsMatch(code, @"^[A-Za-z0-9-]+$"))
                .Select(code => code.Equals("all", System.StringComparison.OrdinalIgnoreCase) ? "all" : $"{code}(-.*)?")
                .Distinct()
                .ToList();
            if (codes.Count == 0) codes.Add("en(-.*)?");

            // Live chat is listed as a subtitle, but it can't be embedded.
            return $"--embed-subs --sub-langs \"{string.Join(",", codes)},-live_chat\"";
        }
    }
}
