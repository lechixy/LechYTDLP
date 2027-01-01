using LechYTDLP.Core;
using LechYTDLP.Util;
using Microsoft.UI.Dispatching;
using System;
using System.Diagnostics;
using System.Linq;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.Marshalling;

namespace LechYTDLP.Services
{
    /// <summary>Shows the progress of all downloads on the app's taskbar button.</summary>
    public sealed partial class TaskbarProgressService
    {
        private readonly nint _window;
        private readonly ITaskbarList3 _taskbar;
        private readonly DispatcherQueueTimer _timer;

        private TaskbarProgressService(nint window, ITaskbarList3 taskbar, DispatcherQueue dispatcher)
        {
            _window = window;
            _taskbar = taskbar;
            _timer = dispatcher.CreateTimer();
            _timer.Interval = TimeSpan.FromMilliseconds(500);
            _timer.Tick += (_, _) => Update();
            App.DownloadService.CurrentQueueUpdated += () => dispatcher.Post(() =>
            {
                if (!MainWindow.IsClosed) _timer.Start();
            });
        }

        /// <summary>Returns null if Windows has no taskbar to show it on. The app works without it.</summary>
        public static TaskbarProgressService? Start(nint window, DispatcherQueue dispatcher)
        {
            try
            {
                Marshal.ThrowExceptionForHR(CoCreateInstance(ClsidTaskbarList, 0, ClsctxInprocServer, typeof(ITaskbarList3).GUID, out var pointer));
                try
                {
                    var taskbar = (ITaskbarList3)new StrategyBasedComWrappers().GetOrCreateObjectForComInstance(pointer, CreateObjectFlags.None);
                    taskbar.HrInit();
                    return new TaskbarProgressService(window, taskbar, dispatcher);
                }
                finally
                {
                    Marshal.Release(pointer);
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Taskbar progress is not available: {ex.Message}");
                return null;
            }
        }

        private void Update()
        {
            if (MainWindow.IsClosed)
            {
                _timer.Stop();
                return;
            }

            try
            {
                var downloads = App.DownloadService.CurrentQueue;
                if (downloads.Count == 0)
                {
                    _timer.Stop();
                    _taskbar.SetProgressState(_window, TaskbarState.None);
                    return;
                }

                var percent = TaskbarPercent.Average([.. downloads.Select(item =>
                    TaskbarPercent.Of(item.Progress, item.Meta.PlaylistCurrentIndex, item.SelectedFormats.Length))]);

                if (downloads.All(item => item.State == DownloadState.Paused))
                {
                    _taskbar.SetProgressValue(_window, (ulong)Math.Max(percent, 1), 100);
                    _taskbar.SetProgressState(_window, TaskbarState.Paused);
                }
                else if (percent == 0)
                {
                    _taskbar.SetProgressState(_window, TaskbarState.Indeterminate);
                }
                else
                {
                    _taskbar.SetProgressState(_window, TaskbarState.Normal);
                    _taskbar.SetProgressValue(_window, (ulong)percent, 100);
                }
            }
            catch (Exception ex) when (ex is COMException or InvalidOperationException)
            {
                // Explorer can be restarting, or the queue changed during the update. The next tick tries again.
                Debug.WriteLine($"Error updating taskbar progress: {ex.Message}");
            }
        }

        private const uint ClsctxInprocServer = 1;
        private static readonly Guid ClsidTaskbarList = new("56FDF344-FD6D-11d0-958A-006097C9A090");

        [LibraryImport("ole32.dll")]
        private static partial int CoCreateInstance(in Guid clsid, nint outer, uint context, in Guid iid, out nint instance);
    }

    public enum TaskbarState
    {
        None = 0,
        Indeterminate = 1,
        Normal = 2,
        Paused = 8
    }

    // The order of the methods is the order in Windows, so the unused ones have to stay.
    [GeneratedComInterface]
    [Guid("ea1afb91-9e28-4b86-90e9-9e9f8a5eefaf")]
    internal partial interface ITaskbarList3
    {
        void HrInit();
        void AddTab(nint window);
        void DeleteTab(nint window);
        void ActivateTab(nint window);
        void SetActiveAlt(nint window);
        void MarkFullscreenWindow(nint window, [MarshalAs(UnmanagedType.Bool)] bool fullscreen);
        void SetProgressValue(nint window, ulong completed, ulong total);
        void SetProgressState(nint window, TaskbarState state);
    }
}
