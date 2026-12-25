using LechYTDLP.Core;

namespace LechYTDLP.Tests;

public class YouTubeTests
{
    const string Sleep = "--sleep-interval 5 --max-sleep-interval 10";

    [Theory]
    [InlineData("https://www.youtube.com/playlist?list=PL1", true, true, Sleep)]
    [InlineData("https://music.youtube.com/playlist?list=PL1", true, true, Sleep)]
    [InlineData("https://youtu.be/a?list=PL1", true, true, Sleep)]
    [InlineData("https://www.youtube.com/watch?v=a", false, true, null)]
    [InlineData("https://www.youtube.com/playlist?list=PL1", true, false, null)]
    [InlineData("https://example.com/?u=youtube.com", true, true, null)]
    [InlineData("https://notyoutube.com/list", true, true, null)]
    [InlineData("bozuk adres", true, true, null)]
    public void Pacing(string url, bool playlist, bool enabled, string? expected) =>
        Assert.Equal(expected, YouTubePacing.GetArgs(url, playlist, enabled));

    [Theory]
    [InlineData("ERROR: Sign in to confirm you're not a bot.", YouTubeError.BotCheck)]
    [InlineData("ERROR: Sign in to confirm you’re not a bot.", YouTubeError.BotCheck)]
    [InlineData("This content isn't available, try again later.", YouTubeError.RateLimited)]
    [InlineData("This content isn’t available, try again later.", YouTubeError.RateLimited)]
    [InlineData("Sign in to confirm your age", YouTubeError.None)]
    [InlineData("Video unavailable", YouTubeError.None)]
    [InlineData(null, YouTubeError.None)]
    public void Classify(string? message, YouTubeError expected) =>
        Assert.Equal(expected, YouTubeErrors.Classify(message));
}
