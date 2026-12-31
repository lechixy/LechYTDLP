using LechYTDLP.Core;

namespace LechYTDLP.Tests;

public class DownloadOptionTests
{
    [Theory]
    [InlineData("en, tr", "en(-.*)?,tr(-.*)?")]
    [InlineData("all", "all")]
    [InlineData("", "en(-.*)?")]
    [InlineData("tr\" --exec calc", "tr", false)]
    public void BuildsSubtitleLanguages(string input, string expected, bool exact = true)
    {
        var args = EmbedArgs.Subtitles(input);
        if (exact) Assert.Equal($"--embed-subs --sub-langs \"{expected},-live_chat\"", args);
        else Assert.Equal(2, args.Count(c => c == '"'));
    }

    [Fact]
    public void SponsorBlockIsOnlyForFullYouTubeVideos()
    {
        Assert.Contains("--sponsorblock-remove sponsor", SponsorBlockArgs.Build("https://youtu.be/x", true, false, "C:\\p"));
        Assert.Null(SponsorBlockArgs.Build("https://youtu.be/x", true, true, "C:\\p"));
        Assert.Null(SponsorBlockArgs.Build("https://youtu.be/x", false, false, "C:\\p"));
        Assert.Null(SponsorBlockArgs.Build("https://vimeo.com/1", true, false, "C:\\p"));
    }

    [Theory]
    [InlineData("1:20", "2:45", 80, 165)]
    [InlineData("80", "", 80, 600)]
    [InlineData("", "0:10.5", 0, 10.5)]
    [InlineData("0", "99:00", 0, 600)]
    [InlineData("1,5", "2", 1.5, 2)]
    public void ReadsClipTimes(string start, string end, double from, double to) =>
        Assert.Equal(new ClipRange(from, to), ClipRange.Parse(start, end, 600));

    [Theory]
    [InlineData("2:00", "1:00")]
    [InlineData("1:75", "")]
    [InlineData("11:00", "")]
    [InlineData("abc", "")]
    [InlineData("-5", "")]
    [InlineData("1:2:3:4", "")]
    [InlineData("1.5:00", "")]
    [InlineData("0:05", "0:05")]
    public void RefusesWrongClipTimes(string start, string end) => Assert.Null(ClipRange.Parse(start, end, 600));

    [Fact]
    public void ClipHasItsOwnFileName()
    {
        Assert.Equal("%(title)s [1.20-1.02.03].%(ext)s", new ClipRange(80, 3723).AddToTemplate("%(title)s.%(ext)s"));
        Assert.Equal("%(title)s [0.05-0.07,5]", new ClipRange(5, 7.5).AddToTemplate("%(title)s"));
        Assert.Contains("\"*80-82.5\"", new ClipRange(80, 82.5).BuildArgs());
    }

    [Fact]
    public void ReadsFFmpegProgress()
    {
        Assert.Equal(71, FFmpegProgress.GetPercent("out_time=00:00:07.128526", 10));
        Assert.Null(FFmpegProgress.GetPercent("out_time=N/A", 10));
        Assert.Null(FFmpegProgress.GetPercent("frame=202", 10));
        Assert.True(FFmpegProgress.IsProgress("stream_0_0_q=28.0"));
        Assert.True(FFmpegProgress.IsProgress("progress=end"));
        Assert.False(FFmpegProgress.IsProgress("[download] 100%"));
    }

    [Fact]
    public void RemembersDownloadedVideos()
    {
        var videos = new DownloadedVideos(["Youtube abC", "", "broken", "Vimeo 12\r"]);

        Assert.True(videos.Contains("youtube", "abC"));
        Assert.True(videos.Contains("Vimeo", "12"));
        Assert.False(videos.Contains("Youtube", "abc"));
        Assert.False(videos.Contains(null, "abC"));
    }

    [Fact]
    public void PlaylistProgressCountsFinishedVideos()
    {
        Assert.Equal(37.5, TaskbarPercent.Of(50, 2, 4));
        Assert.Equal(50, TaskbarPercent.Of(50, 1, 0));
        Assert.Equal(25, TaskbarPercent.Average([50, 0]));
        Assert.Equal(0, TaskbarPercent.Average([]));
    }

    [Theory]
    [InlineData("ISTANBUL sarki", true)]
    [InlineData("şarkı kanal", true)]
    [InlineData("", true)]
    [InlineData("istanbul ankara", false)]
    public void SearchesHistory(string search, bool expected) =>
        Assert.Equal(expected, HistorySearch.Matches(search, "İstanbul Şarkısı", "Kanal", null));
}
