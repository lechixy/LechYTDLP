using CommunityToolkit.WinUI.Animations;
using LechYTDLP.Classes;
using LechYTDLP.Components;
using LechYTDLP.Controllers;
using LechYTDLP.Core;
using LechYTDLP.Services;
using LechYTDLP.Util;
using LechYTDLP.Views;
using Microsoft.UI;
using Microsoft.UI.Composition.SystemBackdrops;
using Microsoft.UI.Input;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Sentry;
using System;
using System.Collections;
using System.Diagnostics;
using System.Linq;
using System.Runtime.Intrinsics.Arm;
using System.Threading.Tasks;
using Windows.ApplicationModel.Activation;
using Windows.ApplicationModel.DataTransfer;
using Windows.ApplicationModel.Resources;
using Windows.System;
using Windows.UI.Notifications;
using WinRT;
using WinRT.Interop;
using static LechYTDLP.Views.SettingsPage;
using static System.Runtime.InteropServices.JavaScript.JSType;

// To learn more about WinUI, the WinUI project structure,
// and more about our project templates, see: http://aka.ms/winui-project-info.

namespace LechYTDLP
{
    /// <summary>
    /// An empty window that can be used on its own or navigated to within a Frame.
    /// </summary>
    public sealed partial class MainWindow : Window
    {
        public int InfoBadgeOpacity = 1;
        public bool IsInitTheme = true;

        /// <summary>True once the window has closed. Its controls throw if they are changed after that.</summary>
        public static bool IsClosed { get; private set; }

        private readonly TaskbarProgressService? _taskbarProgress;

        public MainWindow()
        {
            InitializeComponent();
            App.DialogService = new(this);

            App.NavigationService.Initialize(AppFrame, NavView);

            // Window sizing
            var hWnd = WindowNative.GetWindowHandle(this);
            var windowId = Win32Interop.GetWindowIdFromWindow(hWnd);
            AppWindow appWindow = AppWindow.GetFromWindowId(windowId);
            appWindow.Resize(new Windows.Graphics.SizeInt32(1000, 800));

            // Apply theme to app and listen to events
            AppThemeChanged(SettingsService.AppTheme);
            App.SettingsService.AppThemeChanged += AppThemeChanged;

            // Hide the default system title bar.
            ExtendsContentIntoTitleBar = true;
            // Replace system title bar with the WinUI TitleBar.
            AppTitleBar.Subtitle = $"v{App.GetAppVersion()}";
#if DEBUG
            AppTitleBar.Subtitle += $" ({App.LocalizationService.Get("DevelopmentVersion")} • {App.LocalizationService.Get("Debug")})";
#endif
            SetTitleBar(AppTitleBar);
            ExtendsContentIntoTitleBar = true;

            App.InfoBarService.Register(GlobalInfoBar);
            // App.NavigationService.Navigate<MainPage>();

            _taskbarProgress = TaskbarProgressService.Start(hWnd, DispatcherQueue);

            LogService.BadgeChanged += UpdateLogBadge;
            DownloadsService.OnBadgeChanged += UpdateLogBadge;

            Closed += (_, _) =>
            {
                IsClosed = true;
                LogService.BadgeChanged -= UpdateLogBadge;
                DownloadsService.OnBadgeChanged -= UpdateLogBadge;
            };

            // Apply backdrop and listen to events
            AppBackdropChanged(SettingsService.AppBackdrop, true);
            App.SettingsService.AppBackdropChanged += (backdrop) => AppBackdropChanged(backdrop);

            _ = CheckStartupTasksAsync();

            RootGrid.AddHandler(UIElement.KeyDownEvent, new KeyEventHandler(Global_KeyDown), true);

            AppFrame.Navigated += (s, e) => SentrySdk.AddBreadcrumb($"Navigated to {e.SourcePageType.Name}", "navigation");
        }

        private void Global_KeyDown(object sender, KeyRoutedEventArgs e)
        {
            var ctrl = InputKeyboardSource.GetKeyStateForCurrentThread(VirtualKey.Control)
                .HasFlag(Windows.UI.Core.CoreVirtualKeyStates.Down);

            var shift = InputKeyboardSource.GetKeyStateForCurrentThread(VirtualKey.Shift)
                .HasFlag(Windows.UI.Core.CoreVirtualKeyStates.Down);

            if (e.Key == VirtualKey.F1)
            {
                App.NavigationService.Navigate<SettingsPage>();
                e.Handled = true;
            }

            // CTRL + V → özel yapıştır (mesela link parse et)
            // Text pasted into another text box, such as a search, is not a link to download.
            if (ctrl && e.Key == VirtualKey.V && e.OriginalSource is not TextBox { Name: not "LinkTextBox" })
            {
                HandlePaste();
                e.Handled = true;
            }
        }

        private async void HandlePaste()
        {
            var data = Clipboard.GetContent();

            if (data.Contains(StandardDataFormats.Text))
            {
                var text = await data.GetTextAsync();

                if (SettingsService.DownloadAfterPaste)
                {
                    var links = LinkList.Parse(text);
                    foreach (var link in links.Length > 0 ? links : [text]) await App.DownloadController.SearchAsync(link);
                }
                else
                {
                    // TODO: Show a dialog asking user if they want to download the pasted text (if it's a valid URL) or just paste it in the main page's input box.
                }
            }
        }

        private async Task CheckStartupTasksAsync()
        {
            // 1. Show changelog / what's new dialog first (if updated or first run)
            var shownChangelog = await ChangelogService.CheckAndShowChangelogOnStartupAsync();

            // 2. Then check for available updates
            await CheckForUpdatesOnStartupAsync();

            // 3. Ask for a star once, but not right after the release notes
            await StarService.AskOnStartupAsync(canAsk: !shownChangelog);
        }

        private async Task CheckForUpdatesOnStartupAsync()
        {
            try
            {
                // Check for updates on startup

                // LechYTDLP version check
                var appResult = await UpdateChecker.CheckForUpdateAsync(UpdateChecker.UpdateTarget.App, $"v{App.GetAppVersion()}");

                // A release can be on GitHub before Microsoft Store offers it, so the Store version asks the Store.
                var storeUpdates = StoreUpdateService.IsStoreInstall ? await StoreUpdateService.GetUpdatesAsync() : [];
                var isNewOnGitHub = appResult.Success && appResult.IsUpdateAvailable;

                if (StoreUpdateService.IsStoreInstall ? storeUpdates.Count > 0 : isNewOnGitHub)
                {
                    // The release notes always come from GitHub.
                    var release = !isNewOnGitHub ? null : appResult.Release ?? await ChangelogService.GetReleaseForVersionAsync(appResult.NewestVersion);

                    UserControl? contentDialogContent = null;
                    string dialogTitle;

                    if (release != null)
                    {
                        contentDialogContent = new ChangelogDialog(release, ChangelogMode.UpdateAvailable, appResult.CurrentVersion);
                        dialogTitle = !string.IsNullOrWhiteSpace(release.Name) ? release.Name : App.LocalizationService.Get("UpdateAvailable");
                    }
                    else
                    {
                        if (isNewOnGitHub) contentDialogContent = new UpdateDialog(appResult);
                        dialogTitle = App.LocalizationService.Get("UpdateAvailable");
                    }

                    var dialog = await App.DialogService.ShowAsync(new DialogOptions
                    {
                        Title = dialogTitle,
                        Message = App.LocalizationService.Get(UpdateChecker.AppUpdateNoticeKey),
                        Content = contentDialogContent,
                        PrimaryButtonText = App.LocalizationService.Get("Update"),
                        PrimaryButtonStyle = Application.Current.Resources["AccentButtonStyle"] as Style,
                        CloseButtonText = App.LocalizationService.Get("MaybeLater")
                    });

                    // If user chooses to update, start the update process.
                    if (dialog != DialogResult.Primary) return;

                    if (StoreUpdateService.IsStoreInstall)
                    {
                        await StoreUpdateService.InstallAsync(storeUpdates);
                        return;
                    }

                    // Microsoft Store can't update the GitHub version, so open its download page.
                    await Launcher.LaunchUriAsync(new Uri("https://github.com/lechixy/LechYTDLP/releases/latest"));
                }

                // YT-DLP version check
                var ytDlpresult = await UpdateChecker.CheckForUpdateAsync(UpdateChecker.UpdateTarget.YtDlp, SettingsService._LastKnownYTdlpToolVersion);

                if (ytDlpresult.Success && ytDlpresult.IsUpdateAvailable)
                {
                    var updateDialog = new UpdateDialog(ytDlpresult);
                    var dialog = await App.DialogService.ShowAsync(new DialogOptions
                    {
                        Title = App.LocalizationService.Get("YTdlpUpdateAvailable"),
                        Content = updateDialog,
                        PrimaryButtonText = App.LocalizationService.Get("Update"),
                        PrimaryButtonStyle = Application.Current.Resources["AccentButtonStyle"] as Style,
                        CloseButtonText = App.LocalizationService.Get("MaybeLater")
                    });

                    // If user chooses to update, start the update process.
                    if (dialog != DialogResult.Primary) return;

                    // Show info bar that update is starting.
                    App.InfoBarService.Show(new InfoBarMessage
                    {
                        Title = App.LocalizationService.Get("YTdlpCheckingForUpdates"),
                        Message = "",
                        Severity = InfoBarSeverity.Informational,
                        IsCancelable = false
                    });

                    var update = await App.YtDlp.CheckAndDownloadUpdate();

                    if (update.Status == UpdateStatus.Updated)
                    {
                        App.InfoBarService.Show(new InfoBarMessage
                        {
                            Title = App.LocalizationService.Get("YTdlpUpdatedSuccessfully"),
                            Message = App.LocalizationService.Get("YTdlpUpdatedSuccessfullyMsg", appResult.NewestVersion),
                            Severity = InfoBarSeverity.Success,
                            IsCancelable = true
                        });
                    }
                    else if (update.Status == UpdateStatus.Failed)
                    {
                        App.InfoBarService.Show(new InfoBarMessage
                        {
                            Title = App.LocalizationService.Get("YTdlpUpdateFailed"),
                            Message = "",
                            Severity = InfoBarSeverity.Error,
                            IsCancelable = true
                        });
                    }
                    else // UpToDate
                    {
                        App.InfoBarService.Show(new InfoBarMessage
                        {
                            Title = App.LocalizationService.Get("YTdlpIsUpToDate"),
                            Message = "",
                            Severity = InfoBarSeverity.Success,
                            IsCancelable = true
                        });
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine("Error checking for updates: " + ex.Message);
            }
        }

        public void NavigateToPage(string pageTag)
        {
            var item = NavView.MenuItems
                .OfType<NavigationViewItem>()
                .FirstOrDefault(x => (string)x.Tag == pageTag);
            if (item != null)
            {
                NavView.SelectedItem = item;
            }
        }

        private void UpdateLogBadge(int count, string whichBadge)
        {
            var dispatcher = DispatcherQueue;

            if (dispatcher == null)
                return;

            dispatcher.Post(() =>
            {
                // This may have been queued before the window closed.
                if (IsClosed) return;

                try
                {
                    if (whichBadge == "Log")
                    {
                        if (LogBadge == null)
                            return;

                        LogBadge.Value = count;
                        LogBadge.Visibility =
                            count > 0 ? Visibility.Visible : Visibility.Collapsed;
                    }
                    else if (whichBadge == "Downloads")
                    {
                        if (DownloadsBadge == null)
                            return;

                        DownloadsBadge.Value = count;
                        DownloadsBadge.Visibility =
                            count > 0 ? Visibility.Visible : Visibility.Collapsed;
                    }
                }
                catch (Exception ex)
                {
                    // Updating the badge here would fail again and repeat forever.
                    LogService.Add($"Error updating {whichBadge} badge: {ex.Message}", LogTag.Error, UpdateBadge: false);
                    SentrySdk.CaptureException(ex);
                }
            });
        }

        private void NavView_SelectionChanged(NavigationView sender, NavigationViewSelectionChangedEventArgs args)
        {
            if (args.SelectedItemContainer != null)
            {
                switch (args.SelectedItemContainer.Tag)
                {
                    case "MainPage":
                        App.NavigationService.Navigate<MainPage>();
                        break;
                    case "DownloadsPage":
                        App.NavigationService.Navigate<DownloadsPage>();
                        break;
                    case "OptionsPage":
                        App.NavigationService.Navigate<OptionsPage>();
                        break;
                    case "LogPage":
                        App.NavigationService.Navigate<LogPage>();
                        break;
                    case "Settings":
                        App.NavigationService.Navigate<SettingsPage>();
                        break;
                }
            }
        }

        public void AppThemeChanged(Setting newTheme)
        {
            DispatcherQueue.Post(() =>
            {
                try
                {
                    var root = (FrameworkElement)this.Content;

                    ElementTheme newThemeValue = newTheme.Value switch
                    {
                        "light" => ElementTheme.Light,
                        "dark" => ElementTheme.Dark,
                        "system" => ElementTheme.Default,
                        _ => ElementTheme.Default
                    };

                    // Windows draws the minimize, maximize and close buttons, so they need the theme too.
                    AppWindow.TitleBar.PreferredTheme = newThemeValue switch
                    {
                        ElementTheme.Light => TitleBarTheme.Light,
                        ElementTheme.Dark => TitleBarTheme.Dark,
                        _ => TitleBarTheme.UseDefaultAppMode
                    };

                    bool isChanged = root.RequestedTheme != newThemeValue;

                    if (isChanged)
                    {
                        root.RequestedTheme = newThemeValue;

                        // Show info bar only when theme is changed and not during initialization to avoid showing it on app launch.
                        if (IsInitTheme)
                        {
                            IsInitTheme = false;
                            return;
                        }

                        App.InfoBarService.Show(new InfoBarMessage
                        {
                            Title = App.LocalizationService.Get("ThemeChanged", newTheme.DisplayName),
                            Message = "",
                            Severity = InfoBarSeverity.Success,
                            DurationMs = 3000,
                            IsCancelable = true
                        });
                    }
                }
                catch (Exception ex)
                {
                    LogService.Add($"Error changing theme to {newTheme.DisplayName}: {ex.Message}", LogTag.Error);
                    SentrySdk.CaptureException(ex);
                }
                ;
            });
        }
        public void AppBackdropChanged(Setting newBackdrop, bool _isInitializingTheme = false)
        {
            DispatcherQueue.Post(() =>
            {
                try
                {
                    string currentBackdrop = SystemBackdrop switch
                    {
                        MicaBackdrop mica => mica.Kind switch
                        {
                            MicaKind.BaseAlt => "micaalt",
                            _ => "mica"
                        },
                        DesktopAcrylicBackdrop => "acrylic",
                        null => "none",
                        _ => "unknown"
                    };
                    bool isChanged = currentBackdrop != newBackdrop.Value;

                    switch (newBackdrop.Value)
                    {
                        case "mica":
                            TrySetMicaBackdrop(false);
                            break;
                        case "micaalt":
                            TrySetMicaBackdrop(true);
                            break;
                        case "acrylic":
                            TrySetDesktopAcrylicBackdrop();
                            break;
                        default:
                            SystemBackdrop = null;
                            break;
                    }
                    if (isChanged && !_isInitializingTheme)
                        App.InfoBarService.Show(new InfoBarMessage
                        {
                            Title = isChanged
                           ? App.LocalizationService.Get("BackdropChanged", newBackdrop.DisplayName)
                           : App.LocalizationService.Get("BackdropChangedFailed", newBackdrop.DisplayName),
                            Message = "",
                            Severity = isChanged ? InfoBarSeverity.Success : InfoBarSeverity.Error,
                            DurationMs = 3000,
                            IsCancelable = true
                        });
                }
                catch (Exception ex)
                {
                    LogService.Add($"Error changing backdrop to {newBackdrop.DisplayName}: {ex.Message}", LogTag.Error);
                    SentrySdk.CaptureException(ex);
                }
            });
        }

        public bool TrySetMicaBackdrop(bool useMicaAlt)
        {
            bool IsSupported = MicaController.IsSupported();
            if (IsSupported)
            {
                MicaBackdrop micaBackdrop = new()
                {
                    Kind = useMicaAlt ? MicaKind.BaseAlt : MicaKind.Base
                };
                SystemBackdrop = micaBackdrop;

                return true; // Succeeded.
            }

            return false; // Mica is not supported on this system.
        }

        public bool TrySetDesktopAcrylicBackdrop()
        {
            if (DesktopAcrylicController.IsSupported())
            {
                DesktopAcrylicBackdrop DesktopAcrylicBackdrop = new();
                SystemBackdrop = DesktopAcrylicBackdrop;

                return true; // Succeeded.
            }

            return false; // DesktopAcrylic is not supported on this system.
        }
    }
}