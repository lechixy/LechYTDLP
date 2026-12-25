using System;

namespace LechYTDLP.Core
{
    /// <summary>Adds a pause between YouTube playlist videos to stay under YouTube's request limit.</summary>
    public static class YouTubePacing
    {
        public static string? GetArgs(string? url, bool isPlaylist, bool enabled) =>
            enabled && isPlaylist && IsYouTube(url)
                ? "--sleep-interval 5 --max-sleep-interval 10"
                : null;

        private static bool IsYouTube(string? url)
        {
            if (!Uri.TryCreate(url, UriKind.Absolute, out var uri)) return false;

            var host = uri.Host.ToLowerInvariant();
            return host is "youtu.be" or "youtube.com" || host.EndsWith(".youtube.com");
        }
    }
}
