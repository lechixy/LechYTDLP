using LechYTDLP.Core;

namespace LechYTDLP.Tests;

public class AudioDownloadTests
{
    [Theory]
    [InlineData("extractaudiomp3", null, null, true)]
    [InlineData("bestaudio", null, null, true)]
    [InlineData("bestquality", null, null, false)]
    [InlineData("letytdlpdecide", null, null, false)]
    [InlineData(null, null, "251", true)]
    [InlineData(null, "401", "251", false)]
    [InlineData(null, "401", null, false)]
    [InlineData(null, null, null, false)]
    public void IsAudioOnly(string? preset, string? videoId, string? audioId, bool expected) =>
        Assert.Equal(expected, AudioDownload.IsAudioOnly(preset, videoId, audioId));
}
