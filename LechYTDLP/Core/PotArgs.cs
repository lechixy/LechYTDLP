namespace LechYTDLP.Core
{
    /// <summary>yt-dlp options that make it ask the local PO token server for tokens.</summary>
    public static class PotArgs
    {
        public static string Build(string pluginDir, int port) =>
            $"--plugin-dirs \"{pluginDir}\" " +
            $"--extractor-args \"youtubepot-bgutilhttp:base_url=http://127.0.0.1:{port}\" " +
            "--extractor-args \"youtube:player_client=default,mweb\"";
    }
}
