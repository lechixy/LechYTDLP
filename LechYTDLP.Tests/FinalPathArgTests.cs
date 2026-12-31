using LechYTDLP.Core;

namespace LechYTDLP.Tests;

public class FinalPathArgTests
{
    [Fact]
    public void Build_asks_for_the_path_after_processing() =>
        Assert.Equal(@"--print-to-file ""after_move:filepath"" ""C:\Kayıtlar\abc.path.txt""", FinalPathArg.Build(@"C:\Kayıtlar\abc.path.txt"));

    [Theory]
    [InlineData("C:\\Müzik\\Şarkı： 1_abc.mp3\r\n", "C:\\Müzik\\Şarkı： 1_abc.mp3")]
    [InlineData("C:\\a.mp3\nC:\\b.mp3\n", "C:\\b.mp3")]
    [InlineData("\r\n", null)]
    [InlineData("", null)]
    [InlineData(null, null)]
    public void Parse(string? content, string? expected) =>
        Assert.Equal(expected, FinalPathArg.Parse(content));
}
