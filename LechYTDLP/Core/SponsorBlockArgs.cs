namespace LechYTDLP.Core
{
    /// <summary>yt-dlp options that cut the sponsor segments reported by SponsorBlock users.</summary>
    public static class SponsorBlockArgs
    {
        /// <summary>
        /// The plugin reads the video's duration with FFmpeg, because yt-dlp needs ffprobe for it.
        /// A clip is left as it is: the segment times belong to the full video.
        /// </summary>
        public static string? Build(string? url, bool enabled, bool isClip, string pluginDir) =>
            enabled && !isClip && YouTubePacing.IsYouTube(url)
                ? $"--sponsorblock-remove sponsor --plugin-dirs \"{pluginDir}\""
                : null;
    }
}
