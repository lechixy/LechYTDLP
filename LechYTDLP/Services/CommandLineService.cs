using LechYTDLP.Classes;
using LechYTDLP.Components;
using LechYTDLP.Controllers;
using LechYTDLP.Core;
using Microsoft.UI.Xaml.Controls;
using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using Windows.ApplicationModel;
using Windows.Storage;
using AppInstance = Microsoft.Windows.AppLifecycle.AppInstance;

namespace LechYTDLP.Services
{
    /// <summary>
    /// Adds the links from "lechytdlp --preset 720p link1 link2" to the app. The arguments are saved in a file first,
    /// so an app that is already open can take them over, and no second window opens.
    /// </summary>
    public static partial class CommandLineService
    {
        private const string InstanceKey = "main";
        private static readonly TimeSpan StartTimeout = TimeSpan.FromSeconds(10);

        private static string PendingFolder => Path.Combine(ApplicationData.Current.LocalFolder.Path, "commandline");

        /// <summary>
        /// Runs before the UI starts. Returns true if another process shows the links, so this one can end. The terminal
        /// waits for this process, so it never becomes the app itself.
        /// </summary>
        public static bool TryHandOver(string[] args)
        {
            try
            {
                if (!IsCommand(args))
                {
                    // Every app window registers, so a later command can find it.
                    AppInstance.FindOrRegisterForKey(InstanceKey);
                    return false;
                }

                if (args.Length > 0)
                {
                    Directory.CreateDirectory(PendingFolder);
                    File.WriteAllLines(
                        Path.Combine(PendingFolder, $"{DateTime.UtcNow.Ticks}-{Environment.ProcessId}.txt"),
                        [Environment.CurrentDirectory, .. args.Select(arg => arg.ReplaceLineEndings(" "))]);
                }

                // Commands that run right after each other must not open one window each.
                using var mutex = new Mutex(false, $"{Package.Current.Id.FamilyName}-commandline");
                try { mutex.WaitOne(StartTimeout); }
                catch (AbandonedMutexException) { }

                if (FindApp() is { } app)
                {
                    AllowSetForegroundWindow(app.ProcessId);
                    var activation = AppInstance.GetCurrent().GetActivatedEventArgs();
                    // Waiting directly on the UI thread could block the call that it waits for.
                    Task.Run(async () => await app.RedirectActivationToAsync(activation)).Wait(StartTimeout);
                }
                else
                {
                    Process.Start(new ProcessStartInfo($@"shell:AppsFolder\{Package.Current.Id.FamilyName}!App") { UseShellExecute = true });
                    var wait = Stopwatch.StartNew();
                    while (FindApp() == null && wait.Elapsed < StartTimeout) Thread.Sleep(100);
                }

                mutex.ReleaseMutex();
                return true;
            }
            catch (Exception ex)
            {
                // This process then opens its own window and adds the links there.
                Debug.WriteLine($"Error handing over the command: {ex}");
                return false;
            }
        }

        private static AppInstance? FindApp() => AppInstance.GetInstances().FirstOrDefault(instance => instance.Key == InstanceKey);

        private static bool IsCommand(string[] args)
        {
            // "lechytdlp" without arguments
            if (args.Length == 0)
                return Marshal.PtrToStringUni(GetCommandLine())?.Contains(@"\Microsoft\WindowsApps\", StringComparison.OrdinalIgnoreCase) == true;

            // Windows also uses arguments to start the app from a notification or a lechytdlp: link.
            return !args[0].StartsWith("----", StringComparison.Ordinal) &&
                !args[0].StartsWith("lechytdlp:", StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>Adds the links of all saved commands. Runs on the UI thread.</summary>
        public static void ProcessPending()
        {
            try
            {
                if (!Directory.Exists(PendingFolder)) return;

                foreach (var file in Directory.GetFiles(PendingFolder, "*.txt").Order())
                {
                    var isOld = DateTime.UtcNow - File.GetLastWriteTimeUtc(file) > TimeSpan.FromMinutes(5);
                    var lines = File.ReadAllLines(file);
                    File.Delete(file);
                    // Left over from an app that closed too early. Adding it now would be a surprise.
                    if (isOld || lines.Length < 2) continue;

                    Run(CommandLineRequest.Parse(
                        lines[1..],
                        [.. SettingsService.Presets.Select(preset => preset.Value)],
                        path => File.ReadAllText(Path.Combine(lines[0], path))));
                }
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                LogService.Add($"Error reading the command: {ex.Message}", LogTag.Error);
            }
        }

        private static void Run(CommandLineRequest request)
        {
            foreach (var link in request.Links)
            {
                _ = App.DownloadController.SearchAsync(link.Url, new SearchOptions
                {
                    Preset = SettingsService.Presets.FirstOrDefault(preset => preset.Value == link.Preset)
                });
            }

            if (request.Links.Count > 0)
            {
                var added = App.LocalizationService.Get("CommandLineAdded", request.Links.Count);
                LogService.Add(added, LogTag.App);
                App.InfoBarService.Show(new InfoBarMessage { Title = added, Message = "", Severity = InfoBarSeverity.Success });
            }

            if (request.Problems.Count > 0)
            {
                var problems = string.Join(", ", request.Problems);
                LogService.Add($"{App.LocalizationService.Get("CommandLineProblem")}: {problems}", LogTag.Error);
                App.InfoBarService.Show(new InfoBarMessage
                {
                    Title = App.LocalizationService.Get("CommandLineProblem"),
                    Message = problems,
                    Severity = InfoBarSeverity.Error,
                    ActionButton = new InfoBarButton
                    {
                        Content = App.LocalizationService.Get("CommandLineHelpButton"),
                        ClickAction = () => _ = ShowHelpAsync()
                    },
                    DurationMs = 0,
                    IsCancelable = true
                });
            }

            if (request.Help) _ = ShowHelpAsync();
        }

        private static async Task ShowHelpAsync()
        {
            var presets = string.Join("\n", SettingsService.Presets.Select(preset => $"{preset.Value}: {preset.DisplayName}"));
            await App.DialogService.ShowAsync(new DialogOptions
            {
                Title = App.LocalizationService.Get("CommandLineHelpTitle"),
                Content = new BasicDialog($"{App.LocalizationService.Get("CommandLineHelp")}\n\n{presets}"),
                IsPrimaryEnabled = false,
                CloseButtonText = App.LocalizationService.Get("Close"),
                DefaultButton = ContentDialogButton.Close
            });
        }

        [LibraryImport("kernel32.dll", EntryPoint = "GetCommandLineW")]
        private static partial nint GetCommandLine();

        [LibraryImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static partial bool AllowSetForegroundWindow(uint processId);
    }
}
