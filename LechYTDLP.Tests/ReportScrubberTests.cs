using LechYTDLP.Core;

namespace LechYTDLP.Tests;

public class ReportScrubberTests
{
    [Theory]
    [InlineData("GET https://youtu.be/abc?t=1 failed", "GET <url> failed")]
    [InlineData(@"C:\Users\Ali Şahin\cookies.txt", "<path>")]
    [InlineData(@"""c:\\users\\ayşe\\a.db"" is locked", @"""<path>"" is locked")]
    [InlineData(@"Access to the path 'D:\Ali's videos\Title_channel_id.mp4' is denied.", "Access to the path '<path>' is denied.")]
    [InlineData(@"\\server\home\ali.sahin\x.log", "<path>")]
    [InlineData("file D:/Aile/x.mp4", "file <path>")]
    [InlineData(@"at A.B() in C:\src\Ali\App.cs:line 12", @"at A.B() in <path>\App.cs:line 12")]
    [InlineData("Ayşe Yılmaz has no access", "<user> has no access")]
    [InlineData("disk full", "disk full")]
    [InlineData(null, "")]
    public void Scrub(string? input, string expected) =>
        Assert.Equal(expected, ReportScrubber.Scrub(input, "ayşe yılmaz"));

    [Theory]
    [InlineData(@"D:\Ali\app\LechYTDLP.dll", @"<path>\LechYTDLP.dll")]
    [InlineData("coreclr.dll", "coreclr.dll")]
    [InlineData(null, null)]
    public void ScrubCodePath_keeps_only_the_file_name(string? input, string? expected) =>
        Assert.Equal(expected, ReportScrubber.ScrubCodePath(input));
}
