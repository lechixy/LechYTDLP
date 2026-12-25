using LechYTDLP.Util;
using System;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;

namespace LechYTDLP.Services
{
    /// <summary>Runs the bundled bgutil server, which creates PO tokens for yt-dlp's YouTube requests.</summary>
    public static class PotProviderService
    {
        // Usually about 3 seconds, but up to 30 the first time, while antivirus scans the server's thousands of new files.
        private static readonly TimeSpan StartTimeout = TimeSpan.FromSeconds(60);
        private static readonly HttpClient _http = new() { Timeout = TimeSpan.FromSeconds(2) };
        private static readonly object _lock = new();
        private static Task<int?>? _start;
        private static Process? _process;

        private static string RootDirectory => Path.Combine(AppContext.BaseDirectory, "Tools", "pot");
        public static string PluginDirectory => Path.Combine(RootDirectory, "plugins");

        /// <summary>Only the x64 package has the server's files, because its canvas library has no ARM64 build.</summary>
        public static bool IsAvailable => ToolPathService.BundledDenoPath != null && Directory.Exists(RootDirectory);

        /// <summary>Starts the server if needed and returns its port, or null when it can't run.</summary>
        public static Task<int?> EnsureStartedAsync(CancellationToken ct = default)
        {
            lock (_lock)
            {
                // Callers share one start. Try again if the last one failed or the server has ended since.
                var failed = _start is { IsCompleted: true } && (_start.Result == null || _process?.HasExited != false);
                if (_start == null || failed) _start = Task.Run(StartAsync);
                return _start.WaitAsync(ct);
            }
        }

        private static async Task<int?> StartAsync()
        {
            Process? process = null;
            string? error = null;
            try
            {
                var port = GetFreePort();
                process = Process.Start(new ProcessStartInfo
                {
                    FileName = ToolPathService.BundledDenoPath!,
                    // Offline and without prompts. It can only read its own packages and run the canvas library.
                    Arguments = "run --no-prompt --no-lock --cached-only --node-modules-dir=manual " +
                                "--allow-env --allow-net --allow-ffi=. --allow-read=. " +
                                $"../src/main.ts --host 127.0.0.1 --port {port}",
                    WorkingDirectory = Path.Combine(RootDirectory, "server", "node_modules"),
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    // The package folder is read-only, so Deno needs another place for its cache.
                    EnvironmentVariables =
                    {
                        ["DENO_DIR"] = Path.Combine(ToolPathService.EnsureWorkDirectory(), "deno"),
                        ["NO_COLOR"] = "1"
                    }
                })!;
                KillOnCloseJob.Add(process);

                // Read the output so the server never blocks on a full pipe. It contains tokens, so it isn't logged.
                process.OutputDataReceived += (_, _) => { };
                process.ErrorDataReceived += (_, e) => { if (!string.IsNullOrWhiteSpace(e.Data)) error ??= e.Data; };
                process.BeginOutputReadLine();
                process.BeginErrorReadLine();

                var timer = Stopwatch.StartNew();
                while (timer.Elapsed < StartTimeout && !process.HasExited)
                {
                    try
                    {
                        using var response = await _http.GetAsync($"http://127.0.0.1:{port}/ping");
                        if (response.IsSuccessStatusCode)
                        {
                            _process = process;
                            return port;
                        }
                    }
                    catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException) { }

                    await Task.Delay(200);
                }
            }
            catch (Exception ex)
            {
                error = ex.Message;
            }

            LogService.Add($"PO token server: {error ?? "no answer"}", LogTag.Error);
            try { process?.Kill(); } catch { }
            process?.Dispose();
            return null;
        }

        private static int GetFreePort()
        {
            var listener = new TcpListener(IPAddress.Loopback, 0);
            listener.Start();
            try { return ((IPEndPoint)listener.LocalEndpoint).Port; }
            finally { listener.Stop(); }
        }
    }
}
