namespace LechYTDLP.Core
{
    public static class DownloadSlots
    {
        /// <summary>
        /// Whether no more downloads may start. Running can exceed the limit when the user lowers it mid-download.
        /// </summary>
        public static bool IsFull(int running, int limit) => running >= limit;
    }
}
