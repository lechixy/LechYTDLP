using CommunityToolkit.WinUI;
using LechYTDLP.Core;
using LechYTDLP.Services;
using LechYTDLP.Util;
using Microsoft.UI;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Text;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Data;
using Microsoft.UI.Xaml.Documents;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Navigation;
using Sentry;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.WindowsRuntime;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Color = Windows.UI.Color;
using Windows.ApplicationModel.DataTransfer;
using Windows.Foundation;
using Windows.Foundation.Collections;

// To learn more about WinUI, the WinUI project structure,
// and more about our project templates, see: http://aka.ms/winui-project-info.

namespace LechYTDLP.Views
{
    /// <summary>
    /// An empty page that can be used on its own or navigated to within a Frame.
    /// </summary>
    public sealed partial class LogPage : Page
    {
        // Older logs are left out of the page to keep it fast. "Copy all" still includes them.
        private const int MaxShownLogs = 5000;

        private readonly HashSet<Guid> _shownLogs = [];
        private readonly List<LogItem> _pendingLogs = [];
        private readonly DispatcherQueueTimer _addTimer;

        /// <summary>The theme that the shown logs have their colors from.</summary>
        private ElementTheme? _writtenTheme;

        /// <summary>The line that "Copy" uses when no text is selected.</summary>
        private string _contextLine = string.Empty;

        public LogPage()
        {
            InitializeComponent();

            // Adding logs in groups keeps the app responsive when a tool writes many lines.
            _addTimer = DispatcherQueue.CreateTimer();
            _addTimer.Interval = TimeSpan.FromMilliseconds(150);
            _addTimer.IsRepeating = false;
            _addTimer.Tick += (_, _) => AddPendingLogs();

            LogText.Document.UndoLimit = 0;
            // The text box marks this event as handled, so a normal handler is not called.
            LogText.AddHandler(ContextRequestedEvent, new TypedEventHandler<UIElement, ContextRequestedEventArgs>(OnLogContextRequested), true);
            LogService.LogChanged += OnLogChanged;

            foreach (var log in LogService.GetAll().TakeLast(MaxShownLogs))
                AddLog(log);

            UpdateScrollButton();
            Loaded += (_, _) => AddPendingLogs();
            LogText.ActualThemeChanged += (_, _) => ReloadLogs();
        }

        private static Color GetColor(LogTag tag, bool isLight) => tag switch
        {
            LogTag.Lechixy => isLight ? Color.FromArgb(255, 0, 105, 120) : Colors.Aqua,
            LogTag.YTDLP => isLight ? Color.FromArgb(255, 168, 17, 111) : Colors.MediumVioletRed,
            LogTag.Warning => isLight ? Color.FromArgb(255, 122, 82, 0) : Colors.Gold,
            LogTag.Error => isLight ? Color.FromArgb(255, 179, 38, 30) : Colors.IndianRed,
            LogTag.ApiServer => isLight ? Color.FromArgb(255, 106, 63, 181) : Colors.MediumPurple,
            LogTag.App => isLight ? Color.FromArgb(255, 116, 32, 200) : Colors.BlueViolet,
            _ => isLight ? Color.FromArgb(255, 58, 58, 58) : Colors.LightGray
        };

        /// <summary>Writes all logs again, because the text keeps the colors of the old theme.</summary>
        private void ReloadLogs()
        {
            // The theme also changes while the page opens. No log is written at that point.
            if (MainWindow.IsClosed || _writtenTheme == null || _writtenTheme == LogText.ActualTheme) return;

            LogText.IsReadOnly = false;
            LogText.Document.SetText(TextSetOptions.None, string.Empty);
            LogText.IsReadOnly = true;

            _shownLogs.Clear();
            _pendingLogs.Clear();
            foreach (var log in LogService.GetAll().TakeLast(MaxShownLogs))
                AddLog(log);
            AddPendingLogs();
        }

        private void UpdateScrollButton() =>
            ScrollToBottomButton.Content = App.LocalizationService.Get(
                SettingsService.AutoScrollLogs ? "ScrollingToBottom" : "ScrollingToBottomNot");

        private bool HasSelection => LogText.Document.Selection.Length != 0;

        private void AddLog(LogItem item)
        {
            if (!_shownLogs.Add(item.Id)) return;

            _pendingLogs.Add(item);
            // Starting a running timer would delay it again.
            if (!_addTimer.IsRunning) _addTimer.Start();
        }

        private void AddPendingLogs()
        {
            if (MainWindow.IsClosed || _pendingLogs.Count == 0) return;

            _writtenTheme = LogText.ActualTheme;
            try
            {
                var document = LogText.Document;
                LogText.IsReadOnly = false;
                document.BatchDisplayUpdates();
                try
                {
                    // Neighbours with the same color are added together, which is much faster than one by one.
                    for (int start = 0, end; start < _pendingLogs.Count; start = end)
                    {
                        var tag = _pendingLogs[start].Tag;
                        for (end = start + 1; end < _pendingLogs.Count && _pendingLogs[end].Tag == tag; end++) { }

                        var lines = _pendingLogs[start..end].Select(log => log.Message.ReplaceLineEndings("\r") + "\r");
                        var range = document.GetRange(int.MaxValue - 1, int.MaxValue - 1);
                        range.SetText(TextSetOptions.None, string.Concat(lines));
                        range.CharacterFormat.ForegroundColor = GetColor(tag, LogText.ActualTheme == ElementTheme.Light);
                    }
                }
                finally
                {
                    _pendingLogs.Clear();
                    document.ApplyDisplayUpdates();
                    LogText.IsReadOnly = true;
                }

                ScrollToBottom();
            }
            catch (Exception ex)
            {
                // A log entry here would run this method again and repeat forever.
                Debug.WriteLine($"Error updating log UI: {ex.Message}");
                SentrySdk.CaptureException(ex);
            }
        }

        private void ScrollToBottom()
        {
            // New logs must not move the text while the user has a selection.
            if (!SettingsService.AutoScrollLogs || HasSelection) return;

            LogText.Document.GetRange(int.MaxValue - 1, int.MaxValue - 1).ScrollIntoView(PointOptions.None);
        }

        private void OnLogChanged(LogItem item)
        {
            if (item == null) return;

            DispatcherQueue?.Post(() =>
            {
                if (!MainWindow.IsClosed) AddLog(item);
            });
        }

        protected override void OnNavigatedTo(NavigationEventArgs e)
        {
            base.OnNavigatedTo(e);
            LogService.ResetLog();
        }

        private void OnUnloaded(object sender, RoutedEventArgs e)
        {
            LogService.LogChanged -= OnLogChanged;
            _addTimer.Stop();
        }

        private void OnLogContextRequested(UIElement sender, ContextRequestedEventArgs e)
        {
            _contextLine = string.Empty;
            if (!e.TryGetPosition(LogText, out var point)) return;

            // The position is looked up from the start of the text, not from the visible part.
            point.Y += (LogText.FindDescendant<ScrollViewer>()?.VerticalOffset ?? 0) - LogText.Padding.Top;

            var line = LogText.Document.GetRangeFromPoint(point, PointOptions.ClientCoordinates);
            line.Expand(TextRangeUnit.Paragraph);
            line.GetText(TextGetOptions.None, out var text);
            _contextLine = text.TrimEnd('\r');
        }

        private static void CopyAllLogs() =>
            CopyText(string.Join(Environment.NewLine, LogService.GetAll().Select(log => log.Message)));

        private static void CopyText(string text)
        {
            if (text.Length == 0) return;

            try
            {
                var package = new DataPackage();
                package.SetText(text);
                Clipboard.SetContent(package);
                // Keeps the text on the clipboard after the app closes.
                Clipboard.Flush();
            }
            catch (Exception ex)
            {
                // Another app can be using the clipboard.
                LogService.Add($"Error copying logs: {ex.Message}", LogTag.Error);
                return;
            }

            App.InfoBarService.Show(new InfoBarMessage
            {
                Title = App.LocalizationService.Get("CopiedToClipboard"),
                Message = "",
                Severity = InfoBarSeverity.Informational,
                DurationMs = 3000
            });
        }

        /// <summary>Shows the report, and opens it on GitHub only if the user agrees.</summary>
        private static async Task ReportIssueAsync()
        {
            try
            {
                var repository = Util.Main.GetLink(Util.Links.GitHubRepository);
                (string, string)[] environment =
                [
                    ("LechYTDLP version", App.GetAppVersion()),
                    ("Install source", StoreUpdateService.IsStoreInstall ? "Microsoft Store" : "GitHub Releases"),
                    ("Windows version and architecture", $"{Environment.OSVersion.Version} {RuntimeInformation.OSArchitecture} (app: {RuntimeInformation.ProcessArchitecture})"),
                    ("yt-dlp version", SettingsService._LastKnownYTdlpToolVersion)
                ];
                var logs = LogService.GetAll()
                    .TakeLast(200)
                    .SelectMany(log => log.Message.Split('\n', StringSplitOptions.TrimEntries))
                    .Select(line => IssueReport.ScrubLog(line, Environment.UserName))
                    .ToList();
                var body = IssueReport.FitBody(repository, environment, logs);

                var content = new StackPanel { Spacing = 8 };
                content.Children.Add(new TextBlock { Text = App.LocalizationService.Get("ReportIssueNotice"), TextWrapping = TextWrapping.Wrap });
                content.Children.Add(new TextBox
                {
                    // Without this first, the text box keeps only the first line of the text.
                    AcceptsReturn = true,
                    Text = body.Replace('\n', '\r'),
                    IsReadOnly = true,
                    TextWrapping = TextWrapping.Wrap,
                    FontFamily = new FontFamily("Consolas"),
                    FontSize = 12,
                    Height = 280
                });

                var result = await App.DialogService.ShowAsync(new DialogOptions
                {
                    Title = App.LocalizationService.Get("ReportIssueTitle"),
                    Content = new UserControl { Content = content },
                    PrimaryButtonText = App.LocalizationService.Get("ReportIssueOpen"),
                    PrimaryButtonStyle = Application.Current.Resources["AccentButtonStyle"] as Style
                });
                if (result != DialogResult.Primary) return;

                await Windows.System.Launcher.LaunchUriAsync(new Uri(IssueReport.BuildUrl(repository, body)));
            }
            catch (Exception ex)
            {
                LogService.Add($"Error preparing the report: {ex.Message}", LogTag.Error);
                SentrySdk.CaptureException(ex);
            }
        }

        private void OnClick(object sender, RoutedEventArgs e)
        {
            if (sender is Button button)
            {
                if (button.Name == "ScrollToBottomButton")
                {
                    SettingsService.AutoScrollLogs = !SettingsService.AutoScrollLogs;

                    UpdateScrollButton();
                    ScrollToBottom();
                }
                else if (button.Name == "CopyAllLogsButton")
                {
                    CopyAllLogs();
                }
                else if (button.Name == "ReportIssueButton")
                {
                    _ = ReportIssueAsync();
                }
            }
            else if (sender is MenuFlyoutItem { Name: "Copy" })
            {
                var text = _contextLine;
                if (HasSelection) LogText.Document.Selection.GetText(TextGetOptions.UseCrlf, out text);
                CopyText(text);
            }
        }
    }
}
