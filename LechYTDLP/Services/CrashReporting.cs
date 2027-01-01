using LechYTDLP.Core;
using Microsoft.UI.Xaml;
using Sentry;
using Sentry.Protocol;
using System;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;

namespace LechYTDLP.Services
{
    /// <summary>Sends anonymous crash reports, without links, folders, file names or the user name.</summary>
    public static class CrashReporting
    {
        public static void Init(string dsn, Application app)
        {
            try
            {
                if (!SettingsService.SendCrashReports) return;

                SentrySdk.Init(options =>
                {
                    options.Dsn = dsn;
                    options.Release = $"lechytdlp@{App.GetAppVersion(true)}";
                    options.Environment = "production";
                    // A desktop app has one user, so all threads share the same breadcrumbs and tags.
                    options.IsGlobalModeEnabled = true;

                    // Only errors are sent: no sessions, traces, logs or metrics.
                    options.AutoSessionTracking = false;
                    options.SendDefaultPii = false;
                    options.TracesSampleRate = 0;
                    options.SetBeforeSendLog(_ => null);
                    options.SetBeforeSendMetric(_ => null);

                    // The handlers below replace these. With both, the SDK reports first, without the tags.
                    options.DisableAppDomainUnhandledExceptionCapture();
                    options.DisableUnobservedTaskExceptionCapture();
                    options.DisableWinUiUnhandledExceptionIntegration();

                    options.SetBeforeSend((sentryEvent, _) => TryScrubEvent(sentryEvent));
                    options.SetBeforeBreadcrumb((breadcrumb, _) => ScrubBreadcrumb(breadcrumb));
                });

                AppDomain.CurrentDomain.UnhandledException += (_, e) =>
                {
                    if (e.ExceptionObject is Exception ex)
                        Capture(ex, "AppDomain.UnhandledException", crashed: true);
                };
                TaskScheduler.UnobservedTaskException += (_, e) =>
                    Capture(e.Exception, "TaskScheduler.UnobservedTaskException", crashed: false);
                app.UnhandledException += (_, e) =>
                    Capture(e.Exception, "WinUI.UnhandledException", crashed: true, e.Message);
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Error initializing Sentry: {ex.Message}");
            }
        }

        public static void Capture(Exception exception, string source, bool crashed, string? xamlMessage = null)
        {
            try
            {
                // Without these, Sentry shows a crash as a handled error.
                exception.Data[Mechanism.HandledKey] = !crashed;
                exception.Data[Mechanism.MechanismKey] = source;

                SentrySdk.CaptureException(exception, scope =>
                {
                    scope.SetTag("exception.source", source);
                    scope.SetTag("window.closed", MainWindow.IsClosed ? "yes" : "no");
                    // Errors raised inside WinUI have no stack trace, and only this text can say what failed.
                    if (xamlMessage != null) scope.SetExtra("XamlMessage", xamlMessage);
                    scope.SetExtra("ExceptionType", exception.GetType().FullName);
                    scope.SetExtra("Message", exception.Message);
                    scope.SetExtra("StackTrace", exception.StackTrace ?? "NULL");
                    scope.SetExtra("HResult", $"0x{exception.HResult:X8}");
                });
                SentrySdk.Flush(TimeSpan.FromSeconds(3));
            }
            catch { }
        }

        private static SentryEvent? TryScrubEvent(SentryEvent sentryEvent)
        {
            // Sentry sends the event when this callback throws, so drop it instead.
            try { return ScrubEvent(sentryEvent); }
            catch { return null; }
        }

        private static SentryEvent? ScrubEvent(SentryEvent sentryEvent)
        {
            // The setting can be turned off while the app is running.
            if (!SettingsService.SendCrashReports) return null;

            if (sentryEvent.Message is { } message)
            {
                sentryEvent.Message = new SentryMessage
                {
                    Message = Scrub(message.Message),
                    Formatted = Scrub(message.Formatted)
                };
            }

            foreach (var exception in sentryEvent.SentryExceptions ?? [])
            {
                exception.Value = Scrub(exception.Value);
                ScrubFrames(exception.Stacktrace);

                if (exception.Mechanism is not { } mechanism) continue;
                foreach (var (key, value) in mechanism.Data.ToList())
                    mechanism.Data[key] = Scrub(value?.ToString());
            }

            foreach (var thread in sentryEvent.SentryThreads ?? [])
                ScrubFrames(thread.Stacktrace);

            foreach (var image in sentryEvent.DebugImages ?? [])
            {
                image.CodeFile = ScrubPath(image.CodeFile);
                image.DebugFile = ScrubPath(image.DebugFile);
            }

            foreach (var (key, value) in sentryEvent.Extra.ToList())
                sentryEvent.SetExtra(key, Scrub(value?.ToString()));

            return sentryEvent;
        }

        private static void ScrubFrames(SentryStackTrace? stackTrace)
        {
            foreach (var frame in stackTrace?.Frames ?? [])
            {
                frame.FileName = ScrubPath(frame.FileName);
                frame.AbsolutePath = ScrubPath(frame.AbsolutePath);
            }
        }

        private static string? ScrubPath(string? path) =>
            ReportScrubber.ScrubCodePath(path);

        private static string Scrub(string? text) => ReportScrubber.Scrub(text, Environment.UserName);

        private static Breadcrumb ScrubBreadcrumb(Breadcrumb breadcrumb) =>
            new(Scrub(breadcrumb.Message),
                breadcrumb.Type ?? string.Empty,
                breadcrumb.Data?.ToDictionary(x => x.Key, x => Scrub(x.Value)),
                breadcrumb.Category,
                breadcrumb.Level);
    }
}
