using System;

namespace LechYTDLP.Core
{
    public enum YouTubeError
    {
        None,
        RateLimited,
        BotCheck,
    }

    public static class YouTubeErrors
    {
        public static YouTubeError Classify(string? message)
        {
            if (string.IsNullOrEmpty(message)) return YouTubeError.None;

            // YouTube uses both straight and curly apostrophes.
            var text = message.Replace('\u2019', '\'');

            if (text.Contains("confirm you're not a bot", StringComparison.OrdinalIgnoreCase))
                return YouTubeError.BotCheck;
            if (text.Contains("content isn't available, try again later", StringComparison.OrdinalIgnoreCase))
                return YouTubeError.RateLimited;

            return YouTubeError.None;
        }

        /// <summary>yt-dlp skipped some formats of one YouTube client. Downloads still work with the others.</summary>
        public static bool IsSabrNotice(string message) =>
            message.Contains("YouTube is forcing SABR streaming for this client", StringComparison.Ordinal) ||
            message.Contains("enabled the SABR-only streaming experiment", StringComparison.Ordinal);
    }
}
