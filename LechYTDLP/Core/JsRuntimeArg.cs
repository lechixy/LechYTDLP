using System;
using System.IO;
using System.Linq;

namespace LechYTDLP.Core
{
    /// <summary>Chooses the value of yt-dlp's --js-runtimes option.</summary>
    public static class JsRuntimeArg
    {
        /// <summary>
        /// The user's choice wins if it is installed. Otherwise the bundled Deno is used, if this package has one.
        /// </summary>
        public static string Build(string? setting, string? bundledDenoPath, Func<string, bool> isInstalled)
        {
            var hasBundledDeno = !string.IsNullOrEmpty(bundledDenoPath);
            if (!string.IsNullOrEmpty(setting) && (!hasBundledDeno || isInstalled(setting))) return setting;
            return hasBundledDeno ? $"\"deno:{bundledDenoPath}\"" : "";
        }

        /// <summary>True if yt-dlp can find this runtime in one of the folders of the PATH variable.</summary>
        public static bool IsOnPath(string runtime, string? pathVariable)
        {
            var fileName = runtime == "quickjs" ? "qjs" : runtime;
            string[] extensions = [".exe", ".cmd", ".bat"];

            return (pathVariable ?? "")
                .Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Any(folder => extensions.Any(extension => File.Exists(Path.Combine(folder.Trim('"'), fileName + extension))));
        }
    }
}
