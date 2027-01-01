using LechYTDLP.Services;
using Microsoft.UI.Dispatching;
using System;
using System.Threading.Tasks;

namespace LechYTDLP.Util
{
    public static class DispatcherQueueExtensions
    {
        /// <summary>
        /// Runs code on the UI thread. Use this and not TryEnqueue: an exception inside TryEnqueue closes the app
        /// without raising Application.UnhandledException, so the crash would never be reported.
        /// </summary>
        public static void Post(this DispatcherQueue queue, Action action) => queue.TryEnqueue(() =>
        {
            try { action(); }
            catch (Exception ex)
            {
                CrashReporting.Capture(ex, "DispatcherQueue", crashed: true);
                throw;
            }
        });

        /// <inheritdoc cref="Post(DispatcherQueue, Action)"/>
        public static void Post(this DispatcherQueue queue, Func<Task> action) => queue.TryEnqueue(async () =>
        {
            try { await action(); }
            catch (Exception ex)
            {
                CrashReporting.Capture(ex, "DispatcherQueue", crashed: true);
                throw;
            }
        });
    }
}
