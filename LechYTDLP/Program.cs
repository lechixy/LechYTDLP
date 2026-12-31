using System;
using System.Runtime.InteropServices;

namespace LechYTDLP
{
    public static class Program
    {
        [STAThread]
        private static void Main(string[] args)
        {
            WinRT.ComWrappersSupport.InitializeComWrappers();
            if (Services.CommandLineService.TryHandOver(args)) return;

            XamlGeneratedProgram.XamlGeneratedMain();

            // The UI has shut down. If .NET's normal exit now releases a leftover page or other WinUI object,
            // Microsoft.UI.Xaml.dll crashes (access violation in Page's destructor), so end the process here.
            TerminateProcess(GetCurrentProcess(), 0);
        }

        [DllImport("kernel32.dll")]
        private static extern nint GetCurrentProcess();

        [DllImport("kernel32.dll")]
        private static extern bool TerminateProcess(nint process, uint exitCode);
    }
}
