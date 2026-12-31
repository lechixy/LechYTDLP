using System;
using System.Collections.Generic;

namespace LechYTDLP.Core
{
    /// <summary>Knows which videos were downloaded before. Each line of its file is "extractor id".</summary>
    public sealed class DownloadedVideos
    {
        private readonly HashSet<string> _videos = new(StringComparer.Ordinal);

        /// <summary>Makes yt-dlp add each finished video to the file.</summary>
        public static string BuildArgs(string file) => $"--print-to-file \"after_move:%(extractor_key)s %(id)s\" \"{file}\"";

        public DownloadedVideos(IEnumerable<string> lines)
        {
            foreach (var line in lines)
                if (line.Trim().Split(' ', 2) is [var extractor, var id]) Add(extractor, id);
        }

        public void Add(string? extractor, string? id)
        {
            if (!string.IsNullOrEmpty(extractor) && !string.IsNullOrEmpty(id)) _videos.Add(Key(extractor, id));
        }

        public bool Contains(string? extractor, string? id) =>
            !string.IsNullOrEmpty(extractor) && !string.IsNullOrEmpty(id) && _videos.Contains(Key(extractor, id));

        // Video ids are case-sensitive, site names are not.
        private static string Key(string extractor, string id) => $"{extractor.ToLowerInvariant()} {id}";
    }
}
