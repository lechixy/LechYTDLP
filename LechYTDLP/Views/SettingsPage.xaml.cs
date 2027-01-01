using LechYTDLP.Classes;
using LechYTDLP.Services;
using LechYTDLP.Util;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Data;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Navigation;
using Sentry;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices.WindowsRuntime;
using Windows.Foundation;
using Windows.Foundation.Collections;
using Windows.Storage;
using Windows.System;

// To learn more about WinUI, the WinUI project structure,
// and more about our project templates, see: http://aka.ms/winui-project-info.

namespace LechYTDLP.Views;

/// <summary>
/// An empty page that can be used on its own or navigated to within a Frame.
/// </summary>
public sealed partial class SettingsPage : Page
{
    public class Setting
    {
        public required string DisplayName { get; set; }
        public required string Value { get; set; }
    }
    enum SettingType
    {
        PathYTDLP,
        PathFFMPEG
    }

    private bool _isInitializingTheme = true;

    public SettingsPage()
    {
        InitializeComponent();

        // # Behavior
        OpenFilesInExternalPlayerSwitch.IsOn = SettingsService.OpenFilesInExternalPlayer;
        DownloadAfterPasteSwitch.IsOn = SettingsService.DownloadAfterPaste;
        SendCrashReportsSwitch.IsOn = SettingsService.SendCrashReports;

        // # Customize YT-DLP
        YTDLPPathSetting.PlaceholderText = SettingsService.YTDLPPath;
        YTDLPPathSetting.Text = SettingsService.YTDLPPath;
        YTdlpAutoUpdateSwitch.IsOn = SettingsService.YTdlpAutoUpdate;

        FFmpegPathSetting.PlaceholderText = SettingsService.FFmpegPath;
        FFmpegPathSetting.Text = SettingsService.FFmpegPath;

        JsRuntimeComboBox.ItemsSource = SettingsService.JavaScriptRuntimes;
        JsRuntimeComboBox.SelectedIndex = SettingsService.JavaScriptRuntimes.FindIndex(x => x.Value == SettingsService.JavaScriptRuntime);
        UsePoTokenCard.Visibility = PotProviderService.IsAvailable ? Visibility.Visible : Visibility.Collapsed;
        UsePoTokenSwitch.IsOn = SettingsService.UsePoToken;
        ShowJavaScriptRuntimeNoticeSwitch.IsOn = SettingsService.ShowJavaScriptRuntimeNotice;

        // # Customization
        _isInitializingTheme = true;
        AppThemeComboBox.ItemsSource = SettingsService.Themes;
        AppThemeComboBox.SelectedIndex = SettingsService.Themes.FindIndex(x => x.Value == SettingsService.AppTheme.Value);
        AppBackdropComboBox.ItemsSource = SettingsService.Backdrops;
        AppBackdropComboBox.SelectedIndex = SettingsService.Backdrops.FindIndex(x => x.Value == SettingsService.AppBackdrop.Value);

        // # Developer Options
#if DEBUG
        AppLanguageSetting.IsEnabled = true;
#endif
        AppLanguageComboBox.ItemsSource = SettingsService.Languages;
        AppLanguageComboBox.SelectedIndex = SettingsService.Languages.FindIndex(x => x.Value == SettingsService.AppLanguage.Value);
        _isInitializingTheme = false;
        YTdlpVerboseSettingSwitch.IsOn = SettingsService.UseVerboseLoggingOnYTDLP;
        BlobDataSettingSwitch.IsOn = SettingsService.IsUsingBlobData;
        WriteVideoInfoSettingSwitch.IsOn = SettingsService.WriteVideoInfoJson;

        // # About
        AboutExpander.Description = App.LocalizationService.Get("MadeBy");
        AboutExpanderContent.Text = $"{App.LocalizationService.Get("Version")} {App.GetAppVersion()}";
#if DEBUG
        AboutExpanderContent.Text += $" ({App.LocalizationService.Get("DevelopmentVersion")} • {App.LocalizationService.Get("Debug")})";
#endif
        GithubLink.NavigateUri = new Uri(Util.Main.GetLink(Util.Links.GitHubRepository));

        var whatsNewText = App.LocalizationService.Get("WhatsNew");
        WhatsNewButtonText.Text = (whatsNewText != "No translation") ? whatsNewText : "What's New";
    }

    private async void ThirdPartyLicenses_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            var file = await StorageFile.GetFileFromPathAsync(Path.Combine(AppContext.BaseDirectory, "THIRD-PARTY-NOTICES.txt"));
            await Launcher.LaunchFileAsync(file);
        }
        catch (Exception ex)
        {
            LogService.Add(ex.Message, LogTag.Error);
        }
    }

    private async void StarButton_Click(object sender, RoutedEventArgs e)
    {
        var button = (Button)sender;
        button.IsEnabled = false;
        try
        {
            await StarService.GiveAsync();
        }
        catch (Exception ex)
        {
            LogService.Add(ex.Message, LogTag.Error);
        }
        button.IsEnabled = true;
    }

    private async void WhatsNewButton_Click(object sender, RoutedEventArgs e)
    {
        await ChangelogService.ShowChangelogAsync();
    }

    private void ChangeSetting(SettingType Setting)
    {
        if (Setting == SettingType.PathYTDLP)
        {
            if (YTDLPPathSetting.Text.Length == 0)
            {
                SettingsService.ResetSetting(nameof(SettingsService.YTDLPPath));
                YTDLPPathSetting.PlaceholderText = SettingsService.YTDLPPath;
            }
            else
            {
                SettingsService.YTDLPPath = YTDLPPathSetting.Text;
                // Every time even if the letter changes , it can cause a lot of popups
                // App.InfoBarService.Show(new InfoBarMessage("Setting updated", "", InfoBarSeverity.Success));
            }
        }
        else if (Setting == SettingType.PathFFMPEG)
        {
            if (FFmpegPathSetting.Text.Length == 0)
            {
                SettingsService.ResetSetting(nameof(SettingsService.FFmpegPath));
                FFmpegPathSetting.PlaceholderText = SettingsService.FFmpegPath;
            }
            else
            {
                SettingsService.FFmpegPath = FFmpegPathSetting.Text;
                // Every time even if the letter changes , it can cause a lot of popups
                // App.InfoBarService.Show(new InfoBarMessage("Setting updated", "", InfoBarSeverity.Success));
            }

        }
    }

    private void PathSetting_TextChanged(object sender, TextChangedEventArgs e)
    {
        if (sender is TextBox textBox)
        {
            if (textBox.Name == "YTDLPPathSetting") ChangeSetting(SettingType.PathYTDLP);
            else if (textBox.Name == "FFmpegPathSetting") ChangeSetting(SettingType.PathFFMPEG);
        }
    }

    private async void CheckVersion()
    {
        ApplicationStatusCheck.Description =
            App.LocalizationService.Get("ApplicationStatusCheck");

        CheckDependsButton.IsEnabled = false;
        CheckDependsButton.Content = new ProgressRing
        {
            IsActive = true,
            Width = 20,
            Height = 20,
            VerticalAlignment = VerticalAlignment.Center,
            HorizontalAlignment = HorizontalAlignment.Center
        };

        try
        {
            string YTdlpVersion;

            try
            {
                YTdlpVersion = await YTDLP.CheckExecutable(
                    YTDLP.CheckExecutableApp.YTDLP);
            }
            catch (Exception ex)
            {
                Debug.WriteLine(ex);

                ApplicationStatusCheck.Description =
                    $"⚠️ YT-DLP {App.LocalizationService.Get("ApplicationStatusCheckNotWorking")}";

                return;
            }

            ApplicationStatusCheck.Description =
                $"✅ YT-DLP ({YTdlpVersion}) • " +
                App.LocalizationService.Get("ApplicationStatusCheckCheckingFFmpeg");

            try
            {
                var FFmpegVersion = await YTDLP.CheckExecutable(
                    YTDLP.CheckExecutableApp.FFMPEG);

                ApplicationStatusCheck.Description =
                    $"✅ YT-DLP ({YTdlpVersion}) • ✅ FFmpeg ({FFmpegVersion})";
            }
            catch (Exception ex)
            {
                Debug.WriteLine(ex);

                ApplicationStatusCheck.Description =
                    $"✅ YT-DLP ({YTdlpVersion}) • " +
                    $"⚠️ FFmpeg {App.LocalizationService.Get("ApplicationStatusCheckNotWorking")}";
            }
        }
        finally
        {
            CheckDependsButton.Content =
                App.LocalizationService.Get("Check");

            CheckDependsButton.IsEnabled = true;
        }
    }

    private void Switch_Toggled(object sender, RoutedEventArgs e)
    {
        if (sender is not ToggleSwitch toggleSwitch) return;

        if (toggleSwitch.Name == "BlobDataSettingSwitch")
        {
            SettingsService.IsUsingBlobData = toggleSwitch.IsOn;
        }
        else if (toggleSwitch.Name == "WriteVideoInfoSettingSwitch")
        {
            SettingsService.WriteVideoInfoJson = toggleSwitch.IsOn;
        }
        else if (toggleSwitch.Name == "YTdlpVerboseSettingSwitch")
        {
            SettingsService.UseVerboseLoggingOnYTDLP = toggleSwitch.IsOn;
        }
        else if (toggleSwitch.Name == "YTdlpAutoUpdateSwitch")
        {
            SettingsService.YTdlpAutoUpdate = toggleSwitch.IsOn;
        }
        else if (toggleSwitch.Name == "OpenFilesInExternalPlayerSwitch")
        {
            SettingsService.OpenFilesInExternalPlayer = toggleSwitch.IsOn;
        }
        else if (toggleSwitch.Name == "ShowJavaScriptRuntimeNoticeSwitch")
        {
            SettingsService.ShowJavaScriptRuntimeNotice = toggleSwitch.IsOn;
        }
        else if (toggleSwitch.Name == "UsePoTokenSwitch")
        {
            // The first start is slow, so do it now instead of during the next download.
            if (toggleSwitch.IsOn && !SettingsService.UsePoToken) _ = PotProviderService.EnsureStartedAsync();
            SettingsService.UsePoToken = toggleSwitch.IsOn;
        }
        else if (toggleSwitch.Name == "DownloadAfterPasteSwitch")
        {
            SettingsService.DownloadAfterPaste = toggleSwitch.IsOn;
        }
        else if (toggleSwitch.Name == "SendCrashReportsSwitch")
        {
            SettingsService.SendCrashReports = toggleSwitch.IsOn;
        }
    }

    private async void PickFile(SettingType Which)
    {
        if (App.Window == null) return;
        string? path = null;
        try
        {
            path = await App.PickFileAsync([".exe"], App.Window);
        }
        catch { }
        if (path == null) return;

        if (Which == SettingType.PathYTDLP)
            YTDLPPathSetting.Text = path;
        else if (Which == SettingType.PathFFMPEG)
            FFmpegPathSetting.Text = path;
    }

    private void Button_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button btn) return;

        if (btn.Name == "PickYTdlpButton")
            PickFile(SettingType.PathYTDLP);
        else if (btn.Name == "PickFFmpegButton")
            PickFile(SettingType.PathFFMPEG);
        else if (btn.Name == "CheckDependsButton")
            DispatcherQueue.Post(() =>
            {
                try
                {
                    CheckVersion();
                }
                catch (Exception ex)
                {
                    LogService.Add($"Error checking dependencies: {ex.Message}", LogTag.Error);
                    SentrySdk.CaptureException(ex);
                }
            });
        else if (btn.Name == "CheckYTdlpUpdateButton")
        {
            DispatcherQueue.Post(async () =>
            {
                try
                {
                    CheckYTdlpUpdateButton.IsEnabled = false;
                    CheckYTdlpUpdateButton.Content = new ProgressRing
                    {
                        IsActive = true,
                        Width = 20,
                        Height = 20,
                        VerticalAlignment = VerticalAlignment.Center,
                        HorizontalAlignment = HorizontalAlignment.Center
                    };

                    UpdateResult updateInfo = await App.YtDlp.CheckAndDownloadUpdate();

                    if (updateInfo.Status == UpdateStatus.UpToDate)
                    {
                        YTdlpUpdateCheck.Description = $"✅ {App.LocalizationService.Get("YTdlpIsUpToDate")} ({updateInfo.Message})";
                    }
                    else if (updateInfo.Status == UpdateStatus.Updated)
                    {
                        YTdlpUpdateCheck.Description = $"✅ {App.LocalizationService.Get("YTdlpUpdatedSuccessfully")} ({updateInfo.Message})";
                    }
                    else
                    {
                        YTdlpUpdateCheck.Description = $"⚠️ {App.LocalizationService.Get("YTdlpUpdateCheckFailed")}";
                    }

                    CheckYTdlpUpdateButton.IsEnabled = true;
                    CheckYTdlpUpdateButton.Content = App.LocalizationService.Get("Check");
                }
                catch (Exception ex)
                {
                    LogService.Add($"Error checking for YT-DLP update: {ex.Message}", LogTag.Error);
                    SentrySdk.CaptureException(ex);
                    YTdlpUpdateCheck.Description = $"⚠️ {App.LocalizationService.Get("YTdlpUpdateCheckFailed")}";
                    CheckYTdlpUpdateButton.IsEnabled = true;
                    CheckYTdlpUpdateButton.Content = App.LocalizationService.Get("Check");
                }
            });
        }
        else if (btn.Name == "ImportSettingsButton")
        {
            SettingsService.ImportSettingsFromFile();
        }
        else if (btn.Name == "ExportSettingsButton")
        {
            SettingsService.ExportSettings();
        }
        else if (btn.Name == "DeleteDownloadHistoryButton")
        {
            _ = App.DatabaseService.ClearAllAsync();
        }
    }

    private void SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (sender is not ComboBox comboBox) return;
        if (_isInitializingTheme) return;

        if (comboBox.Name == "JsRuntimeComboBox")
        {
            SettingsService.JavaScriptRuntime = ((Setting)comboBox.SelectedItem).Value;
        }
        else if (comboBox.Name == "AppThemeComboBox")
        {
            var selectedTheme = (Setting)comboBox.SelectedItem;
            SettingsService.AppTheme = selectedTheme;
            App.SettingsService.AppThemeChanged?.Invoke(selectedTheme);
        }
        else if (comboBox.Name == "AppBackdropComboBox")
        {
            var selectedBackdrop = (Setting)comboBox.SelectedItem;
            SettingsService.AppBackdrop = selectedBackdrop;
            App.SettingsService.AppBackdropChanged?.Invoke(selectedBackdrop);
        }
        else if (comboBox.Name == "AppLanguageComboBox")
        {
            var selectedLanguage = (Setting)comboBox.SelectedItem;
            LocalizationService.SetLanguage(selectedLanguage);
        }
    }
}
