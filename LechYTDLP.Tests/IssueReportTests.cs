using LechYTDLP.Core;

namespace LechYTDLP.Tests;

public class IssueReportTests
{
    [Theory]
    [InlineData("❗ ERROR » ERROR: [youtube] dQw4w9WgXcQ: Private video", "dQw4w9WgXcQ")]
    [InlineData("[youtube] dQw4w9WgXcQ: Downloading webpage", "dQw4w9WgXcQ")]
    [InlineData("[youtube:tab] Extracting URL: https://a.com/secret", "secret")]
    [InlineData("[download] Downloading playlist: My secret list", "secret")]
    [InlineData("[download] Destination: C:\\Users\\me\\secret.mp4", "secret")]
    [InlineData("yt-dlp.exe \"https://a.com\" --username secret --password \"se cret\"", "cret")]
    [InlineData("x --password=secret", "secret")]
    [InlineData("x -u secret", "secret")]
    [InlineData("hello melih", "melih")]
    public void HidesPrivateParts(string line, string secret) => Assert.DoesNotContain(secret, IssueReport.ScrubLog(line, "melih"));

    [Fact]
    public void KeepsTheUsefulPart()
    {
        Assert.Equal("ERROR: [youtube] <id>: Private video", IssueReport.ScrubLog("ERROR: [youtube] abc: Private video", null));
        Assert.Contains("--no-color -f best", IssueReport.ScrubLog("--password x --no-color -f best", null));
    }

    [Fact]
    public void KeepsTheNewestLogsThatFit()
    {
        var logs = Enumerable.Range(0, 5000).Select(i => $"line {i} ğüş").ToList();
        var body = IssueReport.FitBody("https://github.com/a/b", [("Version", "1")], logs);

        Assert.Contains("- Version: 1", body);
        Assert.Contains("line 4999", body);
        Assert.DoesNotContain("line 0 ", body);
        Assert.InRange(IssueReport.BuildUrl("https://github.com/a/b", body).Length, 6000, 7500);
    }
}
