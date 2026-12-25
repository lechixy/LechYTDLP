using LechYTDLP.Core;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Windows.Storage;

namespace LechYTDLP.Services
{
    public class ToolPathService
    {
        private const string YtDlpFileName = "yt-dlp.exe";
        private const string FfmpegFileName = "ffmpeg.exe";
        private const string GalleryDLFileName = "gallery-dl.exe";

        public static string ToolsDirectory => Path.Combine(ApplicationData.Current.LocalFolder.Path, "Tools");

        public static string YtDlpPath => Path.Combine(ToolsDirectory, YtDlpFileName);
        public static string FFmpegPath => Path.Combine(ToolsDirectory, FfmpegFileName);
        public static string GalleryDLPath => Path.Combine(ToolsDirectory, GalleryDLFileName);

        /// <summary>The Deno that ships with the app, or null when this package has none (x86).</summary>
        public static string? BundledDenoPath
        {
            get
            {
                var path = Path.Combine(AppContext.BaseDirectory, "Tools", "deno.exe");
                return File.Exists(path) ? path : null;
            }
        }

        public static string GetYtDlpPathFromSettings()
        {
            if (!string.IsNullOrEmpty(SettingsService.YTDLPPath))
                return SettingsService.YTDLPPath as string;

            return YtDlpPath;
        }

        public static string GetFfmpegPathFromSettings()
        {
            if (!string.IsNullOrEmpty(SettingsService.FFmpegPath))
                return SettingsService.FFmpegPath as string;
            return FFmpegPath;
        }

        public static string GetGalleryDLPathFromSettings()
        {
            if (!string.IsNullOrEmpty(SettingsService.GalleryDLPath))
                return SettingsService.GalleryDLPath as string;
            return GalleryDLPath;
        }

        public static void EnsureToolsDirectory()
        {
            Directory.CreateDirectory(ToolsDirectory);
        }

        /// <summary>
        /// A writable folder to run tools from. A packaged app can start in System32, where tools can't write.
        /// </summary>
        public static string EnsureWorkDirectory()
        {
            var path = Path.Combine(ApplicationData.Current.TemporaryFolder.Path, "yt-dlp");
            Directory.CreateDirectory(path);
            return path;
        }

        public enum Tool
        {
            YtDlp,
            FFmpeg,
            GalleryDL,
        }

        private static readonly object _ensureLock = new();

        private static string? GetFileVersion(string path) =>
            File.Exists(path) ? FileVersionInfo.GetVersionInfo(path).FileVersion : null;

        public static bool Ensure(Tool tool)
        {
            lock (_ensureLock)
            {
                EnsureToolsDirectory();

                var (targetPath, fileName) = tool switch
                {
                    Tool.YtDlp => (YtDlpPath, YtDlpFileName),
                    Tool.FFmpeg => (FFmpegPath, FfmpegFileName),
                    Tool.GalleryDL => (GalleryDLPath, GalleryDLFileName),
                    _ => throw new ArgumentException("Unsupported tool.")
                };

                var packagedPath = Path.Combine(
                    AppContext.BaseDirectory,
                    "Tools",
                    fileName);

                // An app update can bring a newer yt-dlp than the copy made by an earlier version.
                var alreadyInstalled = File.Exists(targetPath);
                if (alreadyInstalled && !(tool == Tool.YtDlp && ToolVersion.IsNewer(GetFileVersion(packagedPath), GetFileVersion(targetPath))))
                    return true;

                if (!File.Exists(packagedPath))
                {
                    LogService.Add(
                        $"Embedded {tool} not found at {packagedPath}",
                        LogTag.Error);

                    throw new FileNotFoundException(
                        $"Embedded {tool} not found in /Tools folder.");
                }

                var tempPath =
                    targetPath + "." +
                    Guid.NewGuid().ToString("N") +
                    ".new";

                try
                {
                    File.Copy(packagedPath, tempPath);

                    File.Move(
                        tempPath,
                        targetPath,
                        overwrite: true);

                    // Read again from the new file when it is needed.
                    if (tool == Tool.YtDlp)
                        SettingsService._LastKnownYTdlpToolVersion = string.Empty;

                    return true;
                }
                catch (Exception ex) when (alreadyInstalled && (ex is IOException or UnauthorizedAccessException))
                {
                    // The old copy still works, for example while it is running. The next start tries again.
                    LogService.Add($"{fileName} could not be replaced: {ex.Message}", LogTag.Warning);
                    return true;
                }
                finally
                {
                    // If something failed before Move completed,
                    // don't leave the temporary file behind.
                    try
                    {
                        if (File.Exists(tempPath))
                            File.Delete(tempPath);
                    }
                    catch
                    {
                        // Best effort cleanup.
                    }
                }
            }
        }
    }
}
