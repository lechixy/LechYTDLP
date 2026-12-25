using System;
using System.Diagnostics;
using System.Runtime.InteropServices;

namespace LechYTDLP.Util
{
    /// <summary>Windows ends the processes in this job when the app ends, even if the app crashes.</summary>
    internal static class KillOnCloseJob
    {
        private const int ExtendedLimitInformation = 9;
        private const uint KillOnJobClose = 0x2000;

        // Never closed on purpose: Windows closes it when the app's process ends.
        private static readonly nint _job = Create();

        public static bool Add(Process process) => _job != 0 && AssignProcessToJobObject(_job, process.Handle);

        private static nint Create()
        {
            var job = CreateJobObjectW(0, 0);
            var info = new ExtendedLimits { Basic = { LimitFlags = KillOnJobClose } };
            return job != 0 && SetInformationJobObject(job, ExtendedLimitInformation, ref info, Marshal.SizeOf<ExtendedLimits>())
                ? job
                : 0;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct BasicLimits
        {
            public long PerProcessUserTimeLimit;
            public long PerJobUserTimeLimit;
            public uint LimitFlags;
            public nuint MinimumWorkingSetSize;
            public nuint MaximumWorkingSetSize;
            public uint ActiveProcessLimit;
            public nuint Affinity;
            public uint PriorityClass;
            public uint SchedulingClass;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct ExtendedLimits
        {
            public BasicLimits Basic;
            public ulong ReadOperationCount;
            public ulong WriteOperationCount;
            public ulong OtherOperationCount;
            public ulong ReadTransferCount;
            public ulong WriteTransferCount;
            public ulong OtherTransferCount;
            public nuint ProcessMemoryLimit;
            public nuint JobMemoryLimit;
            public nuint PeakProcessMemoryUsed;
            public nuint PeakJobMemoryUsed;
        }

        [DllImport("kernel32.dll")]
        private static extern nint CreateJobObjectW(nint attributes, nint name);

        [DllImport("kernel32.dll")]
        private static extern bool SetInformationJobObject(nint job, int infoClass, ref ExtendedLimits info, int length);

        [DllImport("kernel32.dll")]
        private static extern bool AssignProcessToJobObject(nint job, nint process);
    }
}
