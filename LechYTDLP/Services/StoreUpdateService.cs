using LechYTDLP.Classes;
using LechYTDLP.Components;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Sentry;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using Windows.ApplicationModel;
using Windows.Services.Store;
using Windows.System;
using WinRT.Interop;

namespace LechYTDLP.Services
{
    /// <summary>Updates the app from inside the app when it was installed from Microsoft Store.</summary>
    public static class StoreUpdateService
    {
        private static readonly Uri StorePage = new("ms-windows-store://pdp/?ProductId=9n28hrk3320g");

        /// <summary>False for the GitHub version, which Microsoft Store can't update.</summary>
        public static bool IsStoreInstall { get; } = GetIsStoreInstall();

        private static bool GetIsStoreInstall()
        {
            try { return Package.Current.SignatureKind == PackageSignatureKind.Store; }
            catch (InvalidOperationException) { return false; } // Not packaged.
        }

        /// <summary>Returns the updates Microsoft Store offers now. Empty if there are none or the Store can't be reached.</summary>
        /// <remarks>Shows no dialog, so it works before the main window is ready.</remarks>
        public static async Task<IReadOnlyList<StorePackageUpdate>> GetUpdatesAsync()
        {
            try
            {
                return await StoreContext.GetDefault().GetAppAndOptionalStorePackageUpdatesAsync();
            }
            catch (Exception ex)
            {
                // The Store throws when there is no internet connection or its service is not running.
                Debug.WriteLine(ex);
                LogService.Add($"Microsoft Store update check failed: {ex.Message}", LogTag.Warning);
                return [];
            }
        }

        /// <summary>Downloads and installs the updates and shows the progress. Must be called on the UI thread.</summary>
        public static async Task InstallAsync(IReadOnlyList<StorePackageUpdate> updates)
        {
            if (!await ConfirmStoppingDownloadsAsync()) return;

            var progressView = new AppUpdateProgress();
            var finished = new TaskCompletionSource();
            var state = StorePackageUpdateState.OtherError;

            _ = App.DialogService.ShowAsync(new DialogOptions
            {
                Title = App.LocalizationService.Get("AppUpdating"),
                Content = progressView,
                IsPrimaryEnabled = false,
                CloseButtonText = string.Empty,
                CloseWhen = finished.Task
            }, isPriority: true);

            try
            {
                // Windows closes the app to install the update. This opens it again afterwards.
                RegisterApplicationRestart(null, RestartNoCrash | RestartNoHang | RestartNoReboot);

                var result = await GetContextWithWindow()
                    .RequestDownloadAndInstallStorePackageUpdatesAsync(updates)
                    .AsTask(new Progress<StorePackageUpdateStatus>(progressView.Update));
                state = result.OverallState;
            }
            catch (Exception ex)
            {
                LogService.Add($"Microsoft Store update failed: {ex.Message}", LogTag.Error);
                SentrySdk.CaptureException(ex);
            }
            finally
            {
                finished.SetResult();
            }

            if (state == StorePackageUpdateState.Completed)
            {
                App.InfoBarService.Show(new InfoBarMessage
                {
                    Title = App.LocalizationService.Get("AppUpdateInstalled"),
                    Message = App.LocalizationService.Get("AppUpdateInstalledMsg"),
                    Severity = InfoBarSeverity.Success,
                    IsCancelable = true,
                    DurationMs = 0
                });
                return;
            }

            // The app keeps running, so Windows must not open it again when it closes later.
            UnregisterApplicationRestart();

            // The user said no in the Windows dialog.
            if (state == StorePackageUpdateState.Canceled) return;

            LogService.Add($"Microsoft Store update ended with: {state}", LogTag.Warning);
            App.InfoBarService.Show(new InfoBarMessage
            {
                Title = App.LocalizationService.Get("AppUpdateFailed"),
                Message = App.LocalizationService.Get("AppUpdateFailedMsg"),
                Severity = InfoBarSeverity.Error,
                ActionButton = new InfoBarButton
                {
                    Content = App.LocalizationService.Get("AppUpdateOpenStore"),
                    ClickAction = () => _ = Launcher.LaunchUriAsync(StorePage)
                },
                IsCancelable = true,
                DurationMs = 0
            });
        }

        private static async Task<bool> ConfirmStoppingDownloadsAsync()
        {
            if (App.DownloadService.DownloadsCount == 0) return true;

            var answer = await App.DialogService.ShowAsync(new DialogOptions
            {
                Title = App.LocalizationService.Get("AppUpdateStopsDownloads"),
                Message = App.LocalizationService.Get("AppUpdateStopsDownloadsMsg"),
                PrimaryButtonText = App.LocalizationService.Get("Update"),
                CloseButtonText = App.LocalizationService.Get("MaybeLater"),
                DefaultButton = ContentDialogButton.Close
            });
            return answer == DialogResult.Primary;
        }

        private static StoreContext GetContextWithWindow()
        {
            var context = StoreContext.GetDefault();
            // The Store shows its own dialogs, and in a desktop app they need an owner window.
            InitializeWithWindow.Initialize(context, WindowNative.GetWindowHandle(App.Window));
            return context;
        }

        private const uint RestartNoCrash = 1, RestartNoHang = 2, RestartNoReboot = 8;

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
        private static extern int RegisterApplicationRestart(string? commandLine, uint flags);

        [DllImport("kernel32.dll")]
        private static extern int UnregisterApplicationRestart();
    }
}
