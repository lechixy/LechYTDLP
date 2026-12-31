using LechYTDLP.Classes;
using LechYTDLP.Util;
using LechYTDLP.Views;
using Microsoft.UI.Xaml.Controls;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;
using System.Threading.Tasks;
using System.Xml.Serialization;
using Windows.Storage;
using static LechYTDLP.Views.SettingsPage;

namespace LechYTDLP.Services
{
    public class SettingsService
    {

        public Action<Setting>? AppThemeChanged;
        public Action<Setting>? AppBackdropChanged;

        private static ApplicationDataContainer Settings =>
            ApplicationData.Current.LocalSettings;

        private static string BasePath = ApplicationData.Current.LocalFolder.Path;

        // # YT-DLP
        public static List<Setting> Presets =
        [
            new() { DisplayName = App.LocalizationService.Get("PresetsIllChoose"), Value = "illchoose" },
            new() { DisplayName = App.LocalizationService.Get("PresetsBestQuality"), Value = "bestquality" },
            new() { DisplayName = App.LocalizationService.Get("PresetsBestQualityVideo"), Value = "bestvideo" },
            new() { DisplayName = App.LocalizationService.Get("PresetsBestQualityAudio"), Value = "bestaudio" },
            new() { DisplayName = App.LocalizationService.Get("PresetsLetYtDlpDecide"), Value = "letytdlpdecide" },
            new() { DisplayName = App.LocalizationService.Get("PresetsCompatible1080pMP4"), Value = "compatible1080pmp4" },
            new() { DisplayName = App.LocalizationService.Get("PresetsCompatible720pMP4"), Value = "compatible720pmp4" },
            new() { DisplayName = App.LocalizationService.Get("PresetsExtractAudioMP3"), Value = "extractaudiomp3" },
            new() { DisplayName = App.LocalizationService.Get("Presets2160p"), Value = "2160p" },
            new() { DisplayName = App.LocalizationService.Get("Presets1440p"), Value = "1440p" },
            new() { DisplayName = App.LocalizationService.Get("Presets1080p"), Value = "1080p" },
            new() { DisplayName = App.LocalizationService.Get("Presets720p"), Value = "720p" },
            new() { DisplayName = App.LocalizationService.Get("Presets480p"), Value = "480p" },
            new() { DisplayName = App.LocalizationService.Get("Presets360p"), Value = "360p" },
        ];
        public static Setting SelectedPreset
        {
            get
            {
                var value = Settings.Values[nameof(SelectedPreset)] as string ?? Presets[0].Value;
                return Presets.FirstOrDefault(p => p.Value == value) ?? Presets[0];
            }
            set
            {
                Settings.Values[nameof(SelectedPreset)] = value.Value;
            }
        }

        // # Logs Page
        public static bool AutoScrollLogs
        {
            get => (bool?)Settings.Values[nameof(AutoScrollLogs)]
                   ?? true;
            set => Settings.Values[nameof(AutoScrollLogs)] = value;
        }

        // # Options
        // File
        public static string FilenameTemplate
        {
            get => (string?)Settings.Values[nameof(FilenameTemplate)]
                   ?? "%(title)s_%(uploader)s_%(id)s.%(ext)s";

            set => Settings.Values[nameof(FilenameTemplate)] = value;
        }
        public static string DownloadPath
        {
            // A relative folder counts from Downloads. An absolute one replaces it.
            get => Path.Combine(LechKnownFolders.GetPath(LechKnownFolder.Downloads),
                                (string?)Settings.Values[nameof(DownloadPath)] ?? string.Empty);

            set => Settings.Values[nameof(DownloadPath)] = value;
        }
        public static bool ForceOverwrites
        {
            get => (bool?)Settings.Values[nameof(ForceOverwrites)]
                   ?? false;
            set => Settings.Values[nameof(ForceOverwrites)] = value;
        }
        public static bool SaveLogOfEachDownload
        {
            get => (bool?)Settings.Values[nameof(SaveLogOfEachDownload)]
                   ?? false;
            set => Settings.Values[nameof(SaveLogOfEachDownload)] = value;
        }
        public static bool EmbedThumbnail
        {
            get => (bool?)Settings.Values[nameof(EmbedThumbnail)]
                   ?? false;
            set => Settings.Values[nameof(EmbedThumbnail)] = value;
        }
        public static bool EmbedAudioMetadata
        {
            get => (bool?)Settings.Values[nameof(EmbedAudioMetadata)]
                   ?? false;
            set => Settings.Values[nameof(EmbedAudioMetadata)] = value;
        }
        public static bool EmbedSubs
        {
            get => (bool?)Settings.Values[nameof(EmbedSubs)]
                   ?? false;
            set => Settings.Values[nameof(EmbedSubs)] = value;
        }
        public static string SubtitleLanguages
        {
            get
            {
                if (Settings.Values[nameof(SubtitleLanguages)] is string languages) return languages;

                var appLanguage = AppLanguage.Value == "system" ? CultureInfo.CurrentUICulture.Name : AppLanguage.Value;
                var code = appLanguage.Split('-')[0];
                return code is "" or "en" ? "en" : $"{code}, en";
            }
            set => Settings.Values[nameof(SubtitleLanguages)] = value;
        }
        public static bool RemoveSponsors
        {
            get => (bool?)Settings.Values[nameof(RemoveSponsors)]
                   ?? false;
            set => Settings.Values[nameof(RemoveSponsors)] = value;
        }
        // Downloads
        public static int ConcurrentDownloads
        {
            get => (int?)Settings.Values[nameof(ConcurrentDownloads)]
                   ?? 3;
            set => Settings.Values[nameof(ConcurrentDownloads)] = value;
        }
        public static int ConcurrentFragments
        {
            get => (int?)Settings.Values[nameof(ConcurrentFragments)]
                   ?? 5;
            set => Settings.Values[nameof(ConcurrentFragments)] = value;
        }
        public static bool PaceYouTubePlaylists
        {
            get => (bool?)Settings.Values[nameof(PaceYouTubePlaylists)]
                   ?? true;
            set => Settings.Values[nameof(PaceYouTubePlaylists)] = value;
        }
        public static bool UsePoToken
        {
            get => (bool?)Settings.Values[nameof(UsePoToken)]
                   ?? false;
            set => Settings.Values[nameof(UsePoToken)] = value;
        }
        // Account
        public static string CookiesfilePath
        {
            get => (string?)Settings.Values[nameof(CookiesfilePath)]
                   ?? string.Empty;
            set => Settings.Values[nameof(CookiesfilePath)] = value;
        }
        // More
        public static string CustomYtDlpParams
        {
            get => (string?)Settings.Values[nameof(CustomYtDlpParams)]
                   ?? string.Empty;
            set => Settings.Values[nameof(CustomYtDlpParams)] = value;
        }

        // # Settings
        // Behavior
        public static bool DownloadAfterPaste
        {
            get => (bool?)Settings.Values[nameof(DownloadAfterPaste)]
                   ?? false;
            set => Settings.Values[nameof(DownloadAfterPaste)] = value;
        }
        public static bool SendCrashReports
        {
            get => (bool?)Settings.Values[nameof(SendCrashReports)]
                   ?? true;
            set => Settings.Values[nameof(SendCrashReports)] = value;
        }
        public static bool OpenFilesInExternalPlayer
        {
            get => (bool?)Settings.Values[nameof(OpenFilesInExternalPlayer)]
                   ?? true;
            set => Settings.Values[nameof(OpenFilesInExternalPlayer)] = value;
        }
        // Customize YT-DLP
        public static string YTDLPPath
        {
            get => (string?)Settings.Values[nameof(YTDLPPath)]
                   ?? Path.Combine(BasePath, "Tools", "yt-dlp.exe");

            set => Settings.Values[nameof(YTDLPPath)] = value;
        }
        public static string FFmpegPath
        {
            get => (string?)Settings.Values[nameof(FFmpegPath)]
                   ?? Path.Combine(BasePath, "Tools", "ffmpeg.exe");

            set => Settings.Values[nameof(FFmpegPath)] = value;
        }
        public static string GalleryDLPath
        {
            get => (string?)Settings.Values[nameof(GalleryDLPath)]
                   ?? Path.Combine(BasePath, "Tools", "gallery-dl.exe");
            set => Settings.Values[nameof(GalleryDLPath)] = value;
        }
        public static List<Setting> JavaScriptRuntimes { get; } =
        [
            new() { DisplayName = ToolPathService.BundledDenoPath is null ? "None" : App.LocalizationService.Get("JsRuntimeBuiltIn"), Value = "" },
            new() { DisplayName = "Deno", Value = "deno" },
            new() { DisplayName = "Node", Value = "node" },
            new() { DisplayName = "Quickjs", Value = "quickjs" },
            new() { DisplayName = "Bun", Value = "bun" },
        ];
        public static string JavaScriptRuntime
        {
            get => (string?)Settings.Values[nameof(JavaScriptRuntime)]
                ?? "";
            set => Settings.Values[nameof(JavaScriptRuntime)] = value;
        }
        public static bool ShowJavaScriptRuntimeNotice
        {
            get => (bool?)Settings.Values[nameof(ShowJavaScriptRuntimeNotice)]
                   ?? true;
            set => Settings.Values[nameof(ShowJavaScriptRuntimeNotice)] = value;
        }
        // Only for this run. A saved value would hide the notice for good if the app closed while it was open.
        public static bool _shownJsDialog { get; set; }
        // # Customization
        public static List<Setting> Languages = [
            new Setting { DisplayName = App.LocalizationService.Get("System"), Value = "system" },
            new Setting { DisplayName = "English", Value = "en-US" },
            new Setting { DisplayName = "Türkçe", Value = "tr-TR" },
            new Setting { DisplayName = "Tiếng Việt", Value = "vi-VN" },
        ];
        public static string? _DefaultSystemLanguageCode
        {
            get
            {
                var value = Settings.Values[nameof(_DefaultSystemLanguageCode)] as string ?? null;
                return value;
            }
            set
            {
                Settings.Values[nameof(_DefaultSystemLanguageCode)] = value;
            }
        }
        public static Setting AppLanguage
        {
            get
            {
                var value = Settings.Values[nameof(AppLanguage)] as string ?? "system";
                return Languages.FirstOrDefault(l => l.Value == value) ?? Languages[0];
            }
            set
            {
                Settings.Values[nameof(AppLanguage)] = value.Value;
            }
        }
        public static List<Setting> Themes { get; } = [
            new Setting { DisplayName = App.LocalizationService.Get("System"), Value = "system" },
            new Setting { DisplayName = App.LocalizationService.Get("Light"), Value = "light" },
            new Setting { DisplayName = App.LocalizationService.Get("Dark"), Value = "dark" },
        ];
        public static Setting AppTheme
        {
            get
            {
                var value = Settings.Values[nameof(AppTheme)] as string ?? "system";
                return Themes.FirstOrDefault(t => t.Value == value) ?? Themes[0];
            }
            set
            {
                Settings.Values[nameof(AppTheme)] = value.Value;
            }
        }
        public static List<Setting> Backdrops { get; } = [
            new Setting { DisplayName = App.LocalizationService.Get("None"), Value = "none" },
            new Setting { DisplayName = "Mica", Value = "mica" },
            new Setting { DisplayName = App.LocalizationService.Get("Acrylic"), Value = "acrylic" },
            new Setting { DisplayName = "MicaAlt", Value = "micaalt" },
        ];
        public static Setting AppBackdrop
        {
            get
            {
                var value = Settings.Values[nameof(AppBackdrop)] as string ?? "micaalt";
                return Backdrops.FirstOrDefault(b => b.Value == value) ?? Backdrops.Last();
            }
            set
            {
                Settings.Values[nameof(AppBackdrop)] = value.Value;
            }
        }
        // # Developer options
        public static bool UseVerboseLoggingOnYTDLP
        {
            get => (bool?)Settings.Values[nameof(UseVerboseLoggingOnYTDLP)]
                   ?? false;
            set => Settings.Values[nameof(UseVerboseLoggingOnYTDLP)] = value;
        }
        public static bool IsUsingBlobData
        {
            get => (bool?)Settings.Values[nameof(IsUsingBlobData)]
                   ?? false;

            set => Settings.Values[nameof(IsUsingBlobData)] = value;
        }
        public static bool WriteVideoInfoJson
        {
            get => (bool?)Settings.Values[nameof(WriteVideoInfoJson)]
                   ?? false;

            set => Settings.Values[nameof(WriteVideoInfoJson)] = value;
        }

        // # Lech YT-DLP Settings
        // These are settings that don't fit in the above categories but are still important to persist, such as whether it's the first run, or update information
        // They are prefixed with '_' to avoid showing up in the settings export, and to indicate that they are more "internal" settings rather than user-facing ones

        // Update checking stuff
        public static bool ShowYTdlpUpdateNotifications
        {
            get => (bool?)Settings.Values[nameof(ShowYTdlpUpdateNotifications)]
                   ?? true;
            set => Settings.Values[nameof(ShowYTdlpUpdateNotifications)] = value;
        }
        public static bool CheckForUpdatesOnStartup
        {
            get => (bool?)Settings.Values[nameof(CheckForUpdatesOnStartup)]
                   ?? true;
            set => Settings.Values[nameof(CheckForUpdatesOnStartup)] = value;
        }
        public static bool YTdlpAutoUpdate
        {
            get => (bool?)Settings.Values[nameof(YTdlpAutoUpdate)]
                   ?? true;
            set => Settings.Values[nameof(YTdlpAutoUpdate)] = value;
        }

        public static string SelectedUpdateChannel
        {
            get => (string?)Settings.Values[nameof(SelectedUpdateChannel)]
                   ?? "stable";
            set => Settings.Values[nameof(SelectedUpdateChannel)] = value;
        }

        // These are used to cache the last known version and the last time we checked for updates
        // so that we don't have to hit the API every time and can still show update notifications based on the cached information
        // App Update Info:
        public static string _LastKnownVersion
        {
            get
            {
                var value = (string?)Settings.Values[nameof(_LastKnownVersion)];

                if (string.IsNullOrEmpty(value))
                {
                    value = $"v{App.GetAppVersion()}";
                    Settings.Values[nameof(_LastKnownVersion)] = value;
                }

                return value;
            }
            set => Settings.Values[nameof(_LastKnownVersion)] = value;
        }
        public static long _LastUpdateCheckAt
        {
            get => (long?)Settings.Values[nameof(_LastUpdateCheckAt)]
                   ?? 0;
            set => Settings.Values[nameof(_LastUpdateCheckAt)] = value;
        }

        // YT-DLP Update Info:
        public static string _LastKnownYTdlpVersion
        {
            get
            {
                var value = (string?)Settings.Values[nameof(_LastKnownYTdlpVersion)];

                if (string.IsNullOrEmpty(value))
                {
                    value = ReadYTdlpVersionInfo();
                    Settings.Values[nameof(_LastKnownYTdlpVersion)] = value;
                }

                return value;
            }
            set => Settings.Values[nameof(_LastKnownYTdlpVersion)] = value;
        }
        public static string _LastKnownYTdlpToolVersion
        {
            get
            {
                var value = (string?)Settings.Values[nameof(_LastKnownYTdlpToolVersion)];

                if (string.IsNullOrEmpty(value))
                {
                    value = ReadYTdlpVersionInfo();
                    Settings.Values[nameof(_LastKnownYTdlpToolVersion)] = value;
                }

                return value;
            }
            set => Settings.Values[nameof(_LastKnownYTdlpToolVersion)] = value;
        }
        public static long _LastYTdlpUpdateCheckAt
        {
            get => (long?)Settings.Values[nameof(_LastYTdlpUpdateCheckAt)]
                   ?? 0;
            set => Settings.Values[nameof(_LastYTdlpUpdateCheckAt)] = value;
        }

        // Other
        public static bool _IsFirstRun
        {
            get => (bool?)Settings.Values[nameof(_IsFirstRun)]
                   ?? true;
            set => Settings.Values[nameof(_IsFirstRun)] = value;
        }
        public static string _LastUsedVersion
        {
            get => (string?)Settings.Values[nameof(_LastUsedVersion)]
                   ?? string.Empty;
            set => Settings.Values[nameof(_LastUsedVersion)] = value;
        }

        // Request for a star on GitHub, see StarService
        public static int _StarDays
        {
            get => (int?)Settings.Values[nameof(_StarDays)]
                   ?? 0;
            set => Settings.Values[nameof(_StarDays)] = value;
        }
        public static int _StarLastDay
        {
            get => (int?)Settings.Values[nameof(_StarLastDay)]
                   ?? 0;
            set => Settings.Values[nameof(_StarLastDay)] = value;
        }
        public static bool _StarAsked
        {
            get => (bool?)Settings.Values[nameof(_StarAsked)]
                   ?? false;
            set => Settings.Values[nameof(_StarAsked)] = value;
        }

        // It's reads version info from the yt-dlp metadata
        public static string ReadYTdlpVersionInfo()
        {
            ToolPathService.Ensure(ToolPathService.Tool.YtDlp); // Ensure the tool is there before trying to read version info, to avoid errors and to make sure we have the most up-to-date version info if it was just updated or downloaded

            if (File.Exists(YTDLPPath))
            {
                try
                {
                    var versionInfo = FileVersionInfo.GetVersionInfo(YTDLPPath);
                    Debug.WriteLine($"Read yt-dlp version info: {versionInfo.FileVersion}");

                    if (!string.IsNullOrEmpty(versionInfo.FileVersion))
                    {
                        return versionInfo.FileVersion;
                    }
                }
                catch (Exception ex)
                {
                    Debug.WriteLine($"Error reading yt-dlp version info: {ex.Message}");
                    LogService.Add($"Error reading yt-dlp version info: {ex.Message}", LogTag.Error);
                }
            }

            return "unknown";
        }

        private static readonly XmlSerializer SettingsSerializer = new(typeof(SettingsExportData));

        [RequiresUnreferencedCode("This method uses reflection to serialize settings, which may be trimmed.")]
        public static void ExportSettings()
        {
            try
            {
                var data = new SettingsExportData();

                foreach (var kvp in Settings.Values)
                {
                    if (kvp.Key.StartsWith('_')) continue;

                    var entry = kvp.Value switch
                    {
                        string s => new SettingEntry { Key = kvp.Key, Type = "string", Value = s },
                        int i => new SettingEntry { Key = kvp.Key, Type = "int", Value = i.ToString() },
                        long l => new SettingEntry { Key = kvp.Key, Type = "long", Value = l.ToString() },
                        double d => new SettingEntry { Key = kvp.Key, Type = "double", Value = d.ToString(CultureInfo.InvariantCulture) },
                        bool b => new SettingEntry { Key = kvp.Key, Type = "bool", Value = b.ToString() },
                        _ => null
                    };

                    if (entry != null) data.Entries.Add(entry);
                }

                var exportPath = Path.Combine(
                    LechKnownFolders.GetPath(LechKnownFolder.Documents),
                    "LechYTDLP_Settings.xml");

                using (var writer = new StreamWriter(exportPath))
                    SettingsSerializer.Serialize(writer, data);

                LogService.Add($"{App.LocalizationService.Get("SettingsExportSuccess")}: {exportPath}", LogTag.App);
                App.InfoBarService.Show(new InfoBarMessage
                {
                    Title = App.LocalizationService.Get("SettingsExportSuccess"),
                    Message = exportPath,
                    Severity = InfoBarSeverity.Success,
                });
            }
            catch (Exception ex)
            {
                LogService.Add($"{App.LocalizationService.Get("SettingsExportFailed")}: {ex.Message}", LogTag.Error);
                App.InfoBarService.Show(new InfoBarMessage
                {
                    Title = App.LocalizationService.Get("SettingsExportFailed"),
                    Message = App.LocalizationService.Get("CheckLogs"),
                    Severity = InfoBarSeverity.Error,
                });
            }
        }

        public static void ImportSettings(List<SettingEntry> entries)
        {
            foreach (var entry in entries)
            {
                if (entry.Key.StartsWith('_')) continue;

                object? value = entry.Type switch
                {
                    "string" => entry.Value,
                    "int" => int.TryParse(entry.Value, out var i) ? i : null,
                    "long" => long.TryParse(entry.Value, out var l) ? l : null,
                    "double" => double.TryParse(entry.Value, NumberStyles.Any,
                                    CultureInfo.InvariantCulture, out var d) ? d : null,
                    "bool" => bool.TryParse(entry.Value, out var b) ? b : null,
                    _ => null
                };

                if (value == null) continue;

                // Özel handling — tema/dil/backdrop
                if (value is string strValue)
                {
                    if (entry.Key == nameof(AppLanguage))
                    {
                        var lang = Languages.FirstOrDefault(l => l.Value == strValue);
                        if (lang != null) LocalizationService.SetLanguage(lang);
                    }
                    else if (entry.Key == nameof(AppTheme))
                    {
                        var theme = Themes.FirstOrDefault(t => t.Value == strValue);
                        if (theme != null) App.SettingsService.AppThemeChanged?.Invoke(theme);
                    }
                    else if (entry.Key == nameof(AppBackdrop))
                    {
                        var backdrop = Backdrops.FirstOrDefault(b => b.Value == strValue);
                        if (backdrop != null) App.SettingsService.AppBackdropChanged?.Invoke(backdrop);
                    }
                }

                Settings.Values[entry.Key] = value;
            }
        }

        [UnconditionalSuppressMessage("Trimming", "IL2026", Justification = "XmlSerializer — trim-safe")]
        public static async void ImportSettingsFromFile(string? file = null)
        {
            var filePath = file;
            if (string.IsNullOrEmpty(file))
            {
                if (App.Window == null) return;
                try
                {
                    filePath = await App.PickFileAsync([".xml"], App.Window);
                } catch { }
            }

            if (string.IsNullOrEmpty(filePath)) return;

            try
            {
                var serializer = new XmlSerializer(typeof(SettingsExportData));
                using var reader = new StreamReader(filePath);
                var data = (SettingsExportData?)serializer.Deserialize(reader);

                if (data?.Entries is { Count: > 0 })
                {
                    ImportSettings(data.Entries);
                    LogService.Add(
                        $"{App.LocalizationService.Get("SettingsImportSuccess")}, " +
                        $"{App.LocalizationService.Get("SettingsImportSuccessMsg", data.Entries.Count)}: {filePath}",
                        LogTag.App);
                    App.InfoBarService.Show(new InfoBarMessage
                    {
                        Title = App.LocalizationService.Get("SettingsImportSuccess"),
                        Message = $"{App.LocalizationService.Get("SettingsImportSuccessMsg", data.Entries.Count)}, " +
                                   $"{App.LocalizationService.Get("SettingImportSuccessNotice")}",
                        Severity = InfoBarSeverity.Success,
                    });
                }
            }
            catch (Exception ex)
            {
                LogService.Add($"{App.LocalizationService.Get("SettingsImportFailed")}: {ex.Message}", LogTag.Error);
                App.InfoBarService.Show(new InfoBarMessage
                {
                    Title = App.LocalizationService.Get("SettingsImportFailed"),
                    Message = App.LocalizationService.Get("CheckLogs"),
                    Severity = InfoBarSeverity.Error,
                });
            }
        }

        public static void ResetSetting(string name) => Settings.Values.Remove(name);
    }
}
