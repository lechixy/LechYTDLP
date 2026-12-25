using System;

namespace LechYTDLP.Core
{
    public static class ToolVersion
    {
        /// <summary>True only when both versions are known and the packaged one is higher.</summary>
        public static bool IsNewer(string? packaged, string? installed) =>
            Version.TryParse(packaged, out var p) && Version.TryParse(installed, out var i) && p > i;
    }
}
