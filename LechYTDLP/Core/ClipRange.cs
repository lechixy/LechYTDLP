using System;
using System.Globalization;
using System.Text.RegularExpressions;

namespace LechYTDLP.Core
{
    /// <summary>The part of a video to download, in seconds.</summary>
    public sealed record ClipRange(double Start, double End)
    {
        private const string Extension = ".%(ext)s";

        public double Length => End - Start;

        /// <summary>
        /// Reads times such as 80, 1:20 or 1:02:03.5. An empty start means the beginning, an empty end the end of the video.
        /// Returns null if a time is wrong or the part is empty.
        /// </summary>
        public static ClipRange? Parse(string? start, string? end, double duration)
        {
            var from = string.IsNullOrWhiteSpace(start) ? 0 : ParseTime(start);
            var to = string.IsNullOrWhiteSpace(end) ? duration : ParseTime(end);
            if (from == null || to == null) return null;

            to = Math.Min(to.Value, duration);
            return from < to ? new ClipRange(from.Value, to.Value) : null;
        }

        private static double? ParseTime(string text)
        {
            var parts = text.Trim().Replace(',', '.').Split(':');
            if (parts.Length > 3) return null;

            double total = 0;
            for (var i = 0; i < parts.Length; i++)
            {
                // Only the seconds can have a fraction.
                var style = i == parts.Length - 1 ? NumberStyles.AllowDecimalPoint : NumberStyles.None;
                if (!double.TryParse(parts[i], style, CultureInfo.InvariantCulture, out var value)) return null;
                if (i > 0 && value >= 60) return null;
                total = total * 60 + value;
            }
            return total;
        }

        /// <summary>
        /// Without the keyframe option the clip would start seconds too early. FFmpeg makes the clip and
        /// reports its progress on the normal output, because the app shows everything on the error output as an error.
        /// </summary>
        public string BuildArgs() =>
            $"--download-sections \"*{Seconds(Start)}-{Seconds(End)}\" --force-keyframes-at-cuts " +
            "--downloader-args \"ffmpeg:-nostats -loglevel error -progress pipe:1\"";

        /// <summary>Adds the times to the file name. Otherwise yt-dlp takes an existing full video for the clip.</summary>
        public string AddToTemplate(string template)
        {
            var suffix = $" [{Label(Start)}-{Label(End)}]";
            return template.EndsWith(Extension, StringComparison.Ordinal)
                ? template[..^Extension.Length] + suffix + Extension
                : template + suffix;
        }

        public override string ToString() => $"{Label(Start, ':')} - {Label(End, ':')}";

        /// <summary>A time as the user would type it, such as 1:20.</summary>
        public static string Format(double value) => Label(value, ':');

        private static string Seconds(double value) => value.ToString("0.###", CultureInfo.InvariantCulture);

        private static string Label(double value, char separator = '.')
        {
            var time = TimeSpan.FromSeconds(value);
            var hours = (int)time.TotalHours;
            var text = hours > 0
                ? $"{hours}{separator}{time.Minutes:00}{separator}{time.Seconds:00}"
                : $"{time.Minutes}{separator}{time.Seconds:00}";
            return time.Milliseconds == 0 ? text : $"{text},{time.Milliseconds:000}".TrimEnd('0');
        }
    }

    /// <summary>Reads the lines that FFmpeg writes with -progress.</summary>
    public static class FFmpegProgress
    {
        private static readonly Regex Line = new(
            @"^(?:frame|fps|stream_\d+_\d+_\w+|bitrate|total_size|out_time|out_time_us|out_time_ms|dup_frames|drop_frames|speed|progress)=");

        public static bool IsProgress(string? line) => line != null && Line.IsMatch(line);

        /// <summary>Returns the finished percentage, or null if the line has no time.</summary>
        public static int? GetPercent(string? line, double length)
        {
            const string key = "out_time=";
            if (line == null || length <= 0 || !line.StartsWith(key, StringComparison.Ordinal)) return null;

            return TimeSpan.TryParse(line[key.Length..], CultureInfo.InvariantCulture, out var time)
                ? (int)Math.Clamp(time.TotalSeconds / length * 100, 0, 100)
                : null;
        }
    }
}
