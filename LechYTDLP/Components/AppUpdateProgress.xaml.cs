using Microsoft.UI.Xaml.Controls;
using Windows.Services.Store;

namespace LechYTDLP.Components
{
    public sealed partial class AppUpdateProgress : UserControl
    {
        // The Store counts the download as the first 80% and the installation as the rest.
        private const double DownloadShare = 0.8;

        public AppUpdateProgress()
        {
            InitializeComponent();
            StatusText.Text = App.LocalizationService.Get("AppUpdatePreparing");
            NoticeText.Text = App.LocalizationService.Get("AppUpdateNotice");
        }

        public void Update(StorePackageUpdateStatus status)
        {
            var downloaded = status.PackageDownloadProgress / DownloadShare;

            if (status.PackageUpdateState == StorePackageUpdateState.Deploying || downloaded >= 1)
            {
                Bar.IsIndeterminate = true;
                StatusText.Text = App.LocalizationService.Get("AppUpdateInstalling");
            }
            else if (status.PackageUpdateState == StorePackageUpdateState.Downloading)
            {
                Bar.IsIndeterminate = false;
                Bar.Value = downloaded;
                StatusText.Text = App.LocalizationService.Get("AppUpdateDownloading", (int)(downloaded * 100));
            }
        }
    }
}
