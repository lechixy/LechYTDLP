using LechYTDLP.Components;
using LechYTDLP.Core;
using LechYTDLP.Services;
using LechYTDLP.Util;
using LechYTDLP.Views;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Sentry;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using static System.Runtime.InteropServices.JavaScript.JSType;

namespace LechYTDLP.Util
{
    public class KnownErrors
    {
        public enum GenericError
        {
            NoFileOrDirectory,
        }

        public static void ShowGenericError(GenericError error)
        {
            if (error == GenericError.NoFileOrDirectory)
            {
                Console.WriteLine($"File cannot be opened.");
                App.InfoBarService.Show(new InfoBarMessage
                {
                    Title = App.LocalizationService.Get("FileCantBeOpened"),
                    Message = App.LocalizationService.Get("FileCantBeOpenedMsg"),
                    Severity = InfoBarSeverity.Error,
                    DurationMs = 5000,
                    IsCancelable = false
                });
            }
        }

        private static readonly Dictionary<YouTubeError, DateTime> _lastYouTubeErrors = [];

        /// <summary>Lets an error show again when the user starts something new.</summary>
        public static void ResetYouTubeErrors()
        {
            lock (_lastYouTubeErrors) _lastYouTubeErrors.Clear();
        }

        private static void ShowYouTubeError(YouTubeError error)
        {
            // A playlist can hit the same error on every video, so show each kind at most once a minute.
            lock (_lastYouTubeErrors)
            {
                var now = DateTime.UtcNow;
                if (_lastYouTubeErrors.TryGetValue(error, out var last) && now - last < TimeSpan.FromMinutes(1)) return;
                _lastYouTubeErrors[error] = now;
            }

            var isBotCheck = error == YouTubeError.BotCheck;
            var offerPoToken = isBotCheck && PotProviderService.IsAvailable && !SettingsService.UsePoToken;
            App.InfoBarService.Show(new InfoBarMessage
            {
                Title = App.LocalizationService.Get(isBotCheck ? "YouTubeBotCheck" : "YouTubeRateLimited"),
                Message = App.LocalizationService.Get(offerPoToken ? "YouTubeBotCheckPoTokenMsg" : isBotCheck ? "YouTubeBotCheckMsg" : "YouTubeRateLimitedMsg"),
                Severity = InfoBarSeverity.Warning,
                ActionButton = isBotCheck
                    ? new InfoBarButton
                    {
                        Content = App.LocalizationService.Get(offerPoToken ? "YouTubeBotCheckPoTokenButton" : "YouTubeBotCheckButton"),
                        ClickAction = () =>
                        {
                            if (offerPoToken) App.NavigationService.Navigate<SettingsPage>();
                            else App.NavigationService.Navigate<OptionsPage>();
                        }
                    }
                    : null,
                DurationMs = 0,
                IsCancelable = true
            });
        }

        public static async Task Check(Exception ex)
        {
            if (ex == null || ex.Message == null) return;

            // There is no yt-dlp executable.
            if (ex.Message.Contains("An error occurred trying to start process"))
            {
                LogService.Add(App.LocalizationService.Get("NoYTdlpExecutableLog", ex.Message), LogTag.Error);
                App.InfoBarService.Show(new InfoBarMessage
                {
                    Title = App.LocalizationService.Get("NoYTdlpExecutable"),
                    Message = App.LocalizationService.Get("NoYTdlpExecutableMsg"),
                    Severity = InfoBarSeverity.Error,
                    DurationMs = 0,
                    IsCancelable = true
                });
            }
            // There is no ffmpeg executable.
            else if (ex.Message.Contains("ffmpeg not found") || ex.Message.Contains("ffmpeg-location"))
            {
                LogService.Add(App.LocalizationService.Get("NoFFmpegExecutableLog", ex.Message), LogTag.Error);
                App.InfoBarService.Show(new InfoBarMessage
                {
                    Title = App.LocalizationService.Get("NoFFmpegExecutable"),
                    Message = App.LocalizationService.Get("NoFFmpegExecutableMsg"),
                    Severity = InfoBarSeverity.Error,
                    DurationMs = 0,
                    IsCancelable = true
                });
            }
            // Link is invalid.
            else if (ex.Message.Contains("is not a valid URL"))
            {
                LogService.Add(App.LocalizationService.Get("InvalidLinkLog", ex.Message), LogTag.Error);
                App.InfoBarService.Show(new InfoBarMessage
                {
                    Title = App.LocalizationService.Get("InvalidLink"),
                    Message = App.LocalizationService.Get("InvalidLinkMsg"),
                    Severity = InfoBarSeverity.Warning,
                    DurationMs = 5000,
                    IsCancelable = false
                });
            }
            // Server sent an empty media response.
            else if (ex.Message.Contains("sent an empty media response"))
            {
                LogService.Add($"Server sent an empty media response {ex.Message}", LogTag.Error);
                App.InfoBarService.Show(new InfoBarMessage
                {
                    Title = "Empty media response",
                    Message = "Maybe passing your cookies for this website from Settings can solve this.",
                    Severity = InfoBarSeverity.Error,
                    DurationMs = 0,
                    IsCancelable = true
                });
            }
            // Video is DRM protected.
            else if (ex.Message.Contains("use DRM protection") || ex.Message.Contains("video is not DRM protected"))
            {
                if (ex.Message.Contains("Please DO NOT open an issue")) return;

                LogService.Add($"{App.LocalizationService.Get("DrmProtectedLog")} {ex.Message}", LogTag.Warning);
                App.InfoBarService.Show(new InfoBarMessage
                {
                    Title = App.LocalizationService.Get("DrmProtected"),
                    Message = App.LocalizationService.Get("DrmProtectedMsg"),
                    Severity = InfoBarSeverity.Warning
                });
            }
            // No JavaScript runtime.
            else if (ex.Message.Contains("No supported JavaScript runtime could be found"))
            {
                LogService.Add(App.LocalizationService.Get("NoJsRuntimeLog", ex.Message), LogTag.Warning);

                if (SettingsService._shownJsDialog) return;
                if (SettingsService.ShowJavaScriptRuntimeNotice)
                {
                    SettingsService._shownJsDialog = true;

                    App.UIThreadDispatcherQueue.Post(async () =>
                    {
                        try
                        {
                            var noJavaScriptRuntimeDialog = new BasicDialog(App.LocalizationService.Get("NoJsRuntimeMsg"));
                            var dialog = await App.DialogService.ShowAsync(new DialogOptions
                            {
                                Title = App.LocalizationService.Get("NoJsRuntime"),
                                Content = noJavaScriptRuntimeDialog,
                                PrimaryButtonText = App.LocalizationService.Get("LearnMore"),
                                PrimaryButtonStyle = Application.Current.Resources["AccentButtonStyle"] as Style,
                                CloseButtonText = App.LocalizationService.Get("DontShowAgain")
                            });

                            // If user chooses to not show the notice again, disable it in settings.
                            // If user chooses to learn more, keep showing the notice until they choose to disable it.
                            if (dialog != DialogResult.Primary) SettingsService.ShowJavaScriptRuntimeNotice = false;
                            else
                            {
                                // Open the lechytdlp wiki page about this issue in the default browser.
                                var uri = new Uri(Main.GetLink(Links.NoJsRuntime));
                                var success = await Windows.System.Launcher.LaunchUriAsync(uri);
                                if (!success)
                                {
                                    LogService.Add($"Failed to launch URI: {uri}", LogTag.Error);
                                }
                            }
                            SettingsService._shownJsDialog = false;
                        }
                        catch (Exception ex)
                        {
                            LogService.Add($"Error showing NoJsRuntime dialog: {ex.Message}", LogTag.Error);
                            SentrySdk.CaptureException(ex);
                        }
                    });
                }
            }
            // YouTube is limiting or blocking requests from this connection.
            else if (YouTubeErrors.Classify(ex.Message) is var youTubeError && youTubeError != YouTubeError.None)
            {
                LogService.Add(ex.Message, LogTag.Error);
                ShowYouTubeError(youTubeError);
            }
            // yt-dlp might be outdated.
            // but can also be caused by other issues as well
            else if (ex.Message.Contains("Confirm you are on the latest version using", StringComparison.OrdinalIgnoreCase))
            {
                // ConfirmLatestVersionLog = "YT-DLP might be outdated. Please confirm you are on the latest version on Settings.";
                // Türkçe = "YT-DLP güncel olmayabilir. Lütfen Ayarlar'dan en son sürümde olduğunuzu doğrulayın.";
                // ConfirmLatestVersion = "YT-DLP might be outdated";
                // ConfirmLatestVersionMsg = "Please confirm you are on the latest version on Settings.";

                LogService.Add($"{App.LocalizationService.Get("ConfirmLatestVersionLog")} {ex.Message}", LogTag.Warning);
                App.InfoBarService.Show(new InfoBarMessage
                {
                    Title = App.LocalizationService.Get("ConfirmLatestVersion"),
                    Message = App.LocalizationService.Get("ConfirmLatestVersionMsg"),
                    Severity = InfoBarSeverity.Warning
                });
            }
            else if (ex.Message.Contains("JS Challenge Provider") && ex.Message.Contains("returned an invalid response"))
            {
                //// JsChallengeProviderInvalidResponseLog = "JS Challenge Provider returned an invalid response: {0}";
                //LogService.Add(App.LocalizationService.Get("JsChallengeProviderInvalidResponseLog", ex.Message), LogTag.Warning);
                return;
            }
            // Cookie file is invalid maybe copied from browser incorrectly.
            // google it: ytdlp 'utf-8' codec can't decode byte 0xfc in position 3998: invalid start byte
            else if (ex.Message.Contains("'utf-8' codec can't decode byte:") && ex.Message.Contains("invalid start byte"))
            {
                // CookieFileInWrongEncodingLog = "Cookie file is invalid, it needs to be in UTF-8 encoding";
                // CookieFileInWrongEncodingLog.Tr = "Çerez dosyası geçersiz, UTF-8 kodlamasında olması gerekiyor";
                LogService.Add($"{App.LocalizationService.Get("CookieFileInWrongEncodingLog")}", LogTag.Error);
                App.InfoBarService.Show(new InfoBarMessage
                {
                    Title = App.LocalizationService.Get("CookieFileInWrongEncoding"),
                    Message = App.LocalizationService.Get("CookieFileInWrongEncodingMsg"),
                    Severity = InfoBarSeverity.Error
                });
            }
            // YouTube is forcing SABR streaming for this client.
            // This is not an error, but yt-dlp throws an exception for some reason. We can just ignore it.
            else if (YouTubeErrors.IsSabrNotice(ex.Message))
            {
                LogService.Add(ex.Message, LogTag.Warning);
            }
            // Unhandled exception.
            else
            {
                LogService.Add(ex.Message, LogTag.Error);

                App.InfoBarService.Show(new InfoBarMessage
                {
                    Title = App.LocalizationService.Get("UnhandledError"),
                    Message = ex.Message.Trim(),
                    Severity = InfoBarSeverity.Error,
                    DurationMs = 0,
                    IsCancelable = true
                });
            }
        }
    }
}
