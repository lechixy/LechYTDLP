using LechYTDLP.Core;

namespace LechYTDLP.Tests;

public class LinkTests
{
    private static readonly string[] Presets = ["illchoose", "bestquality", "extractaudiomp3", "720p"];

    private static CommandLineRequest Parse(params string[] args) => CommandLineRequest.Parse(args, Presets, path =>
        path == "urls.txt" ? "# my list\r\nhttps://a.com/1\r\n\r\nhttps://a.com/2" : throw new FileNotFoundException());

    [Fact]
    public void SplitsOnSpacesTabsAndLines() =>
        Assert.Equal(["a", "b", "c"], LinkList.Split(" a\tb\r\nc  a\n"));

    [Fact]
    public void ParseKeepsOnlyLinksAndSkipsComments() =>
        Assert.Equal(["https://a.com/1", "http://b.com"], LinkList.Parse("# https://no.com\n; https://no.com\nsee https://a.com/1 ok\nhttp://b.com\nhttps://a.com/1\nC:\\x"));

    [Theory]
    [InlineData("https://a.com/\" --exec calc")]
    [InlineData("https://a.com/\"--exec=calc")]
    [InlineData("file:///C:/x")]
    [InlineData("--exec")]
    [InlineData(null)]
    public void RefusesWhatIsNotAWebLink(string? text) => Assert.False(LinkList.IsLink(text));

    [Fact]
    public void PresetAppliesToTheLinksAfterIt()
    {
        var request = Parse("https://a.com/0", "--preset", "720p", "https://a.com/1", "https://a.com/2", "-p", "mp3", "https://a.com/3", "--preset=BESTQUALITY", "https://a.com/4");

        Assert.Empty(request.Problems);
        Assert.Equal([null, "720p", "720p", "extractaudiomp3", "bestquality"], request.Links.Select(link => link.Preset));
    }

    [Fact]
    public void WrongPresetSkipsItsLinks()
    {
        var request = Parse("--preset", "8k", "https://a.com/1", "--preset", "720p", "https://a.com/2");

        Assert.Equal(["--preset 8k"], request.Problems);
        Assert.Equal([new CommandLineLink("https://a.com/2", "720p")], request.Links);
    }

    [Fact]
    public void ReadsLinksFromFile()
    {
        var request = Parse("-p", "ask", "--file", "urls.txt", "-f", "missing.txt");

        Assert.Equal([new("https://a.com/1", "illchoose"), new CommandLineLink("https://a.com/2", "illchoose")], request.Links);
        Assert.Equal(["-f missing.txt"], request.Problems);
    }

    [Fact]
    public void ReportsUnknownAndIncompleteArguments()
    {
        Assert.Equal(["--exec", "calc"], Parse("--exec", "calc").Problems);
        Assert.Equal(["--preset"], Parse("--preset").Problems);
        Assert.True(Parse("--help").Help);
    }
}
