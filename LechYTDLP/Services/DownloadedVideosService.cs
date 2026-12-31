using LechYTDLP.Classes;
using LechYTDLP.Core;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Windows.Storage;

namespace LechYTDLP.Services
{
    public static class DownloadedVideosService
    {
        /// <summary>yt-dlp adds each finished video to this file.</summary>
        public static string FilePath => Path.Combine(ApplicationData.Current.LocalFolder.Path, "downloaded.txt");

        public static async Task<DownloadedVideos> LoadAsync()
        {
            var videos = new DownloadedVideos(File.Exists(FilePath) ? await File.ReadAllLinesAsync(FilePath) : []);

            // Downloads from before the file existed are only in the history.
            foreach (var item in (await App.DatabaseService.GetAllAsync()).Where(item => item.State == DownloadState.Completed))
            {
                if (item.Type == InfoType.Video)
                {
                    if (item.SelectedFormat?.Clip == null) videos.Add(item.Info.ExtractorKey, item.Info.Id);
                    continue;
                }

                foreach (var format in item.SelectedFormats)
                    if (item.Info.Entries?.ElementAtOrDefault(format.Index) is { } video) videos.Add(video.IeKey, video.Id);
            }

            return videos;
        }
    }
}
