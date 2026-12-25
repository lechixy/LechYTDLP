using LechYTDLP.Classes;
using LechYTDLP.Controllers;
using LechYTDLP.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.UI;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Data;
using Microsoft.UI.Xaml.Media;
using Microsoft.Windows.ApplicationModel.Resources;
using Microsoft.Windows.AppLifecycle;
using Microsoft.Windows.Globalization;
using Sentry;
using System;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using System.Threading.Tasks;
using Windows.ApplicationModel;
using Windows.ApplicationModel.Activation;
using Windows.Storage;
using Windows.Storage.Pickers;
using WinRT.Interop;
using static LechYTDLP.Views.SettingsPage;
using static System.Runtime.InteropServices.JavaScript.JSType;

// To learn more about WinUI, the WinUI project structure,
// and more about our project templates, see: http://aka.ms/winui-project-info.

namespace LechYTDLP
{
    /// <summary>
    /// Provides application-specific behavior to supplement the default Application class.
    /// </summary>
    public partial class App : Application
    {
        public static Window? Window { get; private set; }
        public static DispatcherQueue UIThreadDispatcherQueue { get; private set; } = null!;

        /// <summary>
        /// Application version string in the format of "Major.Minor.Build", e.g. "1.0.0"
        /// </summary>
        /// https://stackoverflow.com/questions/28635208/retrieve-the-current-app-version-from-package
        /// <param name="addVersionPrefix">Whether to add the "v" prefix to the version string. Default is false.</param>
        public static string GetAppVersion(bool addVersionPrefix = false)
        {
            try
            {
                // 1. Try to get the MSIX package version (Packaged environment)
                Package package = Package.Current;
                PackageId packageId = package.Id;
                PackageVersion version = packageId.Version;

                string versionString = $"{version.Major}.{version.Minor}.{version.Build}";
                return addVersionPrefix ? $"v{versionString}" : versionString;
            }
            catch (InvalidOperationException)
            {
                // 2. Fallback to Assembly version (Unpackaged environment / Debugging)
                Version? assemblyVersion = Assembly.GetEntryAssembly()?.GetName().Version;

                if (assemblyVersion != null)
                {
                    return $"{assemblyVersion.Major}.{assemblyVersion.Minor}.{assemblyVersion.Build}";
                }

                // 3. If all else fails, return a default version string
                return addVersionPrefix ? "v1.0.0" : "1.0.0";
            }
        }

        public Action? WindowInitialized;

        // Api Server for browser extension
        public static LocalApiServer ApiServer { get; private set; } = null!;

        // Tools
        public static YTDLP YtDlp { get; } = new();
        //public static GalleryDL GalleryDL { get; } = new();

        // Services
        public static SettingsService SettingsService => ServiceContainer.Get<SettingsService>();
        public static DownloadsService DownloadService => ServiceContainer.Get<DownloadsService>();
        public static NavigationService NavigationService => ServiceContainer.Get<NavigationService>();
        public static InfoBarService InfoBarService => ServiceContainer.Get<InfoBarService>();
        public static DatabaseService DatabaseService => ServiceContainer.Get<DatabaseService>();
        public static DialogService DialogService { get; set; } = null!;
        public static LogService LogService => ServiceContainer.Get<LogService>();
        public static LocalizationService LocalizationService => ServiceContainer.Get<LocalizationService>();

        // Controllers
        public static DownloadController DownloadController { get; } = new();

        // Configuration
        private static readonly IConfiguration Configuration = new ConfigurationBuilder()
            .SetBasePath(AppContext.BaseDirectory)
            .AddJsonFile("appsettings.Local.json", optional: false, reloadOnChange: false)
        .Build();

        // Sentry
        private static readonly bool IsSentryEnabled = Configuration.GetValue<bool>("Sentry:Enabled");
        private static readonly string DefaultSentryDsn = Configuration.GetValue<string>("Sentry:Dsn") ?? "";

        // Helpers
        public static JsonElement SampleJson { get; private set; }

        [UnconditionalSuppressMessage("Trimming", "IL2026:Members annotated with 'RequiresUnreferencedCodeAttribute' require dynamic access otherwise can break functionality when trimming application code", Justification = "<Pending>")]
        public static JsonSerializerOptions JsonSerializerOptions = new()
        {
            WriteIndented = true,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            TypeInfoResolver = new DefaultJsonTypeInfoResolver()
        };

        /// <summary>
        /// Initializes the singleton application object.  This is the first line of authored code
        /// executed, and as such is the logical equivalent of main() or WinMain().
        /// </summary>
        public App()
        {
            InitializeComponent();
            ServiceContainer.Configure();

#if !DEBUG
            if (IsSentryEnabled && !string.IsNullOrEmpty(DefaultSentryDsn))
                CrashReporting.Init(DefaultSentryDsn, this);
#endif
        }


        /// <summary>
        /// Invoked when the application is launched.
        /// </summary>
        /// <param name="args">Details about the launch request and process.</param>
        protected override void OnLaunched(Microsoft.UI.Xaml.LaunchActivatedEventArgs args)
        {
            Window = new MainWindow();

            Window.Activate();
            UIThreadDispatcherQueue = DispatcherQueue.GetForCurrentThread();

            var activatedArgs = Microsoft.Windows.AppLifecycle.AppInstance.GetCurrent().GetActivatedEventArgs();
            var activationKind = activatedArgs.Kind;
            if (activationKind == ExtendedActivationKind.Protocol)
            {
                var protocolArgs = activatedArgs.Data as IProtocolActivatedEventArgs;
                Uri? uri = protocolArgs?.Uri;
                if (uri == null) return;
                LogService.Add($"{LocalizationService.Get("ProtocolActivation")}: {uri}", LogTag.Lechixy);
                if (uri.Host == "open")
                {
                    // The URL to open is in the query parameter "url", e.g. lechytdlp://open?url=https%3A%2F%2Fwww.youtube.com%2Fwatch%3Fv%3DdQw4w9WgXcQ&browser=Chrome&version=1.0.0
                    var url = System.Web.HttpUtility.ParseQueryString(uri.Query).Get("url");
                    // If the url parameter is not empty, add it to the download list
                    if (!string.IsNullOrEmpty(url))
                    {
                        var extensionBrowser = System.Web.HttpUtility.ParseQueryString(uri.Query).Get("browser") ?? LocalizationService.Get("UnknownBrowser");
                        var extensionVersion = System.Web.HttpUtility.ParseQueryString(uri.Query).Get("version") ?? LocalizationService.Get("UnknownVersion");
                        BrowserAddedMediaHandler(new RequestData
                        {
                            Url = url,
                            ExtensionBrowser = extensionBrowser,
                            ExtensionVersion = extensionVersion,
                        });
                    }
                }
            }

            WindowInitialized?.Invoke();

            _ = DatabaseService.InitializeAsync();

            LocalizationService.SetDefaultLanguageBasedOnSystem();

            // Ensure tools are available
            try
            {
                ToolPathService.Ensure(ToolPathService.Tool.YtDlp);
            }
            catch (Exception ex)
            {
                // The app stays usable, and a path can be chosen in Settings.
                SentrySdk.CaptureException(ex);
                LogService.Add($"yt-dlp could not be prepared: {ex.Message}", LogTag.Error);
            }
            try
            {
                ToolPathService.Ensure(ToolPathService.Tool.FFmpeg);
            }
            catch (Exception ex)
            {
                // The app stays usable without FFmpeg, and a path can be chosen in Settings.
                SentrySdk.CaptureException(ex);
                LogService.Add(LocalizationService.Get("NoFFmpegExecutableLog", ex.Message), LogTag.Error);
                InfoBarService.Show(new InfoBarMessage
                {
                    Title = LocalizationService.Get("NoFFmpegExecutable"),
                    Message = LocalizationService.Get("NoFFmpegExecutableMsg"),
                    Severity = InfoBarSeverity.Error,
                    IsCancelable = true,
                    DurationMs = 0
                });
            }
            //ToolPathService.Ensure(ToolPathService.Tool.GalleryDL);

            // Load filename_dumpdata.json for filename template preview in options page
            var path = Path.Combine(AppContext.BaseDirectory, "Assets", "filename_dumpdata.json");
            var jsonString = File.ReadAllText(path);
            SampleJson = JsonDocument.Parse(jsonString).RootElement;

            // Start API server
            ApiServer = new LocalApiServer();
            ApiServer.Start();

            // First log <3
            LogService.Add(LocalizationService.Get("FirstLog"), LogTag.Lechixy, false);

            // Listen for download requests from the browser extension
            ApiServer.DownloadRequested += (data) => BrowserAddedMediaHandler(data);

            // If it's the first run, show a welcome message and ask if the user wants to import settings from the old settings file.
            if (SettingsService._IsFirstRun)
            {
                // YOU reference because of Joe Goldberg ofc.
                LogService.Add(LocalizationService.Get("FirstRun"), LogTag.Lechixy, false);

                // Check if old settings file exists for importing settings
                var oldSettingsPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "LechYTDLP_Settings.xml");
                // If the old settings file exists, show an info bar to ask the user if they want to import settings
                if (File.Exists(oldSettingsPath))
                {
                    LogService.Add(LocalizationService.Get("ImportOldSettingsNotice"), LogTag.Lechixy, false);
                    InfoBarService.Show(new InfoBarMessage
                    {
                        Title = LocalizationService.Get("ImportOldSettings"),
                        Message = LocalizationService.Get("ImportOldSettingsMsg"),
                        Severity = InfoBarSeverity.Informational,
                        ActionButton = new InfoBarButton
                        {
                            Content = LocalizationService.Get("Import"),
                            ClickAction = () =>
                            {
                                SettingsService.ImportSettingsFromFile(oldSettingsPath);
                                LogService.Add("Settings imported successfully", LogTag.Lechixy, false);
                            }
                        },
                        IsCancelable = true,
                        DurationMs = 0
                    });
                }

                SettingsService._IsFirstRun = false;
            }
            else if (!string.IsNullOrEmpty(SettingsService._LastUsedVersion) &&
                     !string.Equals(ChangelogService.NormalizeVersion(SettingsService._LastUsedVersion),
                                    ChangelogService.NormalizeVersion(GetAppVersion()),
                                    StringComparison.OrdinalIgnoreCase))
            {
                LogService.Add(LocalizationService.Get("AppUpdated"), LogTag.Lechixy, false);
            }
        }

        private async void BrowserAddedMediaHandler(RequestData data)
        {
            LogService.Add(LocalizationService.Get("ExtensionAddedMediaLog", data.ExtensionBrowser, data.Url), LogTag.ApiServer);
            InfoBarService.Show(new InfoBarMessage
            {
                Title = LocalizationService.Get("ExtensionAddedMediaInfoBarMsg", data.ExtensionBrowser),
                Message = data.Url,
                Severity = InfoBarSeverity.Success,
            });
            await DownloadController.SearchAsync(data.Url, new SearchOptions { ForceDialog = true });
        }

        public static async Task<string?> PickFileAsync(
            string[] filterExtensions,
            Window window)
        {
            if (window == null)
                throw new ArgumentNullException(nameof(window));

            if (filterExtensions == null || filterExtensions.Length == 0)
                throw new ArgumentException(
                    "At least one file extension is required.",
                    nameof(filterExtensions));

            var picker = new FileOpenPicker();

            foreach (var extension in filterExtensions)
            {
                var filter = extension.Trim().ToLowerInvariant();

                if (!filter.StartsWith('.'))
                    filter = "." + filter;

                picker.FileTypeFilter.Add(filter);
            }

            var hwnd = WindowNative.GetWindowHandle(window);

            if (hwnd == IntPtr.Zero)
                throw new InvalidOperationException("Window HWND is invalid.");

            InitializeWithWindow.Initialize(picker, hwnd);

            var file = await picker.PickSingleFileAsync();

            return file?.Path;
        }

        public static async Task<string?> PickFolderAsync(Window window)
        {
            var picker = new FolderPicker();
            picker.FileTypeFilter.Add("*");
            picker.SuggestedStartLocation = PickerLocationId.Downloads;
            var hwnd = WindowNative.GetWindowHandle(window);
            InitializeWithWindow.Initialize(picker, hwnd);
            StorageFolder folder = await picker.PickSingleFolderAsync();
            if (folder != null)
            {
                return folder.Path;
            }
            return null;
        }
    }

    public partial class LogTagToBrushConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, string language)
        {
            return value switch
            {
                LogTag.Lechixy => new SolidColorBrush(Colors.Aqua),
                LogTag.YTDLP => new SolidColorBrush(Colors.MediumVioletRed),
                LogTag.Warning => new SolidColorBrush(Colors.Gold),
                LogTag.Error => new SolidColorBrush(Colors.IndianRed),
                LogTag.ApiServer => new SolidColorBrush(Colors.MediumPurple),
                LogTag.App => new SolidColorBrush(Colors.BlueViolet),
                _ => new SolidColorBrush(Colors.LightGray)
            };
        }
        public object ConvertBack(object value, Type targetType, object parameter, string language)
            => throw new NotImplementedException();
    }

}
