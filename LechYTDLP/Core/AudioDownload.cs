namespace LechYTDLP.Core
{
    public static class AudioDownload
    {
        /// <summary>True if the chosen preset or formats give a file without video.</summary>
        public static bool IsAudioOnly(string? preset, string? videoId, string? audioId) =>
            preset != null
                ? preset is "extractaudiomp3" or "bestaudio"
                : string.IsNullOrEmpty(videoId) && !string.IsNullOrEmpty(audioId);
    }
}
