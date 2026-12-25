namespace LechYTDLP.Core
{
    /// <summary>Chooses the value of yt-dlp's --js-runtimes option.</summary>
    public static class JsRuntimeArg
    {
        /// <summary>The user's choice wins. Otherwise the bundled Deno is used, if this package has one.</summary>
        public static string Build(string? setting, string? bundledDenoPath)
        {
            if (!string.IsNullOrEmpty(setting)) return setting;
            return string.IsNullOrEmpty(bundledDenoPath) ? "" : $"\"deno:{bundledDenoPath}\"";
        }
    }
}
