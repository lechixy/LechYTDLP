using System;

namespace LechYTDLP.Core
{
    /// <summary>Decides when the app asks for a star on GitHub. It asks once, after it was opened on several days.</summary>
    public static class StarRequest
    {
        public const int DaysBeforeAsking = 3;

        /// <summary>Counts the day if the app was not opened on it before. Days between two uses don't matter.</summary>
        public static (int Days, int LastDay) RecordDay(int days, int lastDay, DateOnly today) =>
            today.DayNumber == lastDay ? (days, lastDay) : (days + 1, today.DayNumber);

        public static bool IsDue(int days, bool asked) => !asked && days >= DaysBeforeAsking;
    }
}
