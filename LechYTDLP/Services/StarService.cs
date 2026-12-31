using LechYTDLP.Components;
using LechYTDLP.Core;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Windows.System;

namespace LechYTDLP.Services
{
    /// <summary>Asks for a star on GitHub and gives it when the user agrees.</summary>
    public static class StarService
    {
        private const string StarEndpoint = "user/starred/lechixy/LechYTDLP";

        /// <summary>Asks once, when the app was opened on several days and is not busy.</summary>
        public static async Task AskOnStartupAsync(bool canAsk)
        {
            try
            {
                (SettingsService._StarDays, SettingsService._StarLastDay) =
                    StarRequest.RecordDay(SettingsService._StarDays, SettingsService._StarLastDay, DateOnly.FromDateTime(DateTime.Now));
                if (!canAsk || !StarRequest.IsDue(SettingsService._StarDays, SettingsService._StarAsked)) return;

                // Somebody who gave a star already is not asked.
                if (await RunGitHubCliAsync("GET"))
                {
                    SettingsService._StarAsked = true;
                    return;
                }

                await Task.Delay(1500);
                // It stays due, so the next start asks.
                if (MainWindow.IsClosed || App.DownloadController.ActiveRequests.Count > 0 || App.DialogService.CurrentDialogType != null) return;

                await ShowDialogAsync();
            }
            catch (Exception ex)
            {
                LogService.Add($"Error asking for a star: {ex.Message}", LogTag.Warning);
            }
        }

        public static async Task ShowDialogAsync()
        {
            SettingsService._StarAsked = true;
            var result = await App.DialogService.ShowAsync(new DialogOptions
            {
                Title = App.LocalizationService.Get("StarDialogTitle"),
                Content = new StarDialog(),
                PrimaryButtonText = App.LocalizationService.Get("StarGive"),
                PrimaryButtonStyle = Application.Current.Resources["AccentButtonStyle"] as Style,
                CloseButtonText = App.LocalizationService.Get("Close")
            });
            if (result == DialogResult.Primary) await GiveAsync();
        }

        /// <summary>Gives the star with the user's GitHub CLI. Without it, only the website can do that, so the page opens.</summary>
        public static async Task GiveAsync()
        {
            SettingsService._StarAsked = true;
            if (await RunGitHubCliAsync("PUT"))
            {
                App.InfoBarService.Show(new InfoBarMessage
                {
                    Title = App.LocalizationService.Get("StarThanks"),
                    Message = App.LocalizationService.Get("StarThanksMsg"),
                    Severity = InfoBarSeverity.Success,
                    DurationMs = 5000
                });
                return;
            }

            await Launcher.LaunchUriAsync(new Uri(Util.Main.GetLink(Util.Links.GitHubRepository)));
        }

        /// <summary>GET succeeds if the user gave a star, PUT gives it. False also means that the GitHub CLI is missing or signed out.</summary>
        private static async Task<bool> RunGitHubCliAsync(string method)
        {
            var path = (Environment.GetEnvironmentVariable("PATH") ?? string.Empty)
                .Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Where(Path.IsPathFullyQualified)
                .Select(folder => Path.Combine(folder, "gh.exe"))
                .FirstOrDefault(File.Exists);
            if (path == null) return false;

            try
            {
                var start = new ProcessStartInfo(path)
                {
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    RedirectStandardInput = true,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true
                };
                foreach (var argument in (string[])["api", "--hostname", "github.com", "--silent", "--method", method, StarEndpoint])
                    start.ArgumentList.Add(argument);
                start.Environment["GH_PROMPT_DISABLED"] = "1";

                using var process = Process.Start(start);
                if (process == null) return false;

                process.StandardInput.Close();
                process.OutputDataReceived += (_, _) => { };
                process.ErrorDataReceived += (_, _) => { };
                process.BeginOutputReadLine();
                process.BeginErrorReadLine();

                using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(8));
                try
                {
                    await process.WaitForExitAsync(timeout.Token);
                }
                catch (OperationCanceledException)
                {
                    process.Kill();
                    return false;
                }
                return process.ExitCode == 0;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"GitHub CLI failed: {ex.Message}");
                return false;
            }
        }
    }
}
