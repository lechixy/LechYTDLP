using System.Collections.Generic;
using System.Linq;

namespace LechYTDLP.Core
{
    public static class TaskbarPercent
    {
        /// <summary>Progress of one download. A playlist starts again at 0 for each video, so its finished videos count too.</summary>
        public static double Of(int progress, int currentVideo, int videoCount) =>
            videoCount > 1 ? (currentVideo - 1 + progress / 100.0) / videoCount * 100 : progress;

        /// <summary>Progress shown for all downloads together.</summary>
        public static int Average(IReadOnlyCollection<double> downloads) =>
            downloads.Count == 0 ? 0 : (int)System.Math.Clamp(downloads.Average(), 0, 100);
    }
}
