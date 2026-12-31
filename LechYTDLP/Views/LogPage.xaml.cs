using CommunityToolkit.WinUI;
using LechYTDLP.Services;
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
using System.Runtime.InteropServices.WindowsRuntime;
using System.Text.RegularExpressions;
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
        private readonly LogTagToBrushConverter _brushes = new();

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
                        range.CharacterFormat.ForegroundColor = ((SolidColorBrush)_brushes.Convert(tag, typeof(Brush), null!, string.Empty)).Color;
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

            DispatcherQueue?.TryEnqueue(() =>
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
