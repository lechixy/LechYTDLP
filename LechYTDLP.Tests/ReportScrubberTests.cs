using LechYTDLP.Core;

namespace LechYTDLP.Tests;

public class ReportScrubberTests
{
    [Theory]
    [InlineData("GET https://youtu.be/abc?t=1 failed", "GET <url> failed")]
    [InlineData(@"C:\Users\Ali Şahin\cookies.txt", @"<user>\cookies.txt")]
    [InlineData(@"""c:\\users\\ayşe\\a.db""", @"""<user>\\a.db""")]
    [InlineData("disk full", "disk full")]
    [InlineData(null, "")]
    public void Scrub(string? input, string expected) =>
        Assert.Equal(expected, ReportScrubber.Scrub(input));
}
