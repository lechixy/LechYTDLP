using LechYTDLP.Core;
using Xunit;

namespace LechYTDLP.Tests
{
    public class PotArgsTests
    {
        [Fact]
        public void BuildsQuotedFolderAndPort()
        {
            Assert.Equal(
                "--plugin-dirs \"C:\\Uygulama Klasörü\\pot\" " +
                "--extractor-args \"youtubepot-bgutilhttp:base_url=http://127.0.0.1:5123\" " +
                "--extractor-args \"youtube:player_client=default,mweb\"",
                PotArgs.Build(@"C:\Uygulama Klasörü\pot", 5123));
        }

        [Theory]
        [InlineData("https://www.youtube.com/watch?v=jNQXAC9IVRw", true)]
        [InlineData("https://youtu.be/jNQXAC9IVRw", true)]
        [InlineData("https://notyoutube.com/watch", false)]
        [InlineData(null, false)]
        public void RecognizesYouTubeLinks(string? url, bool expected)
        {
            Assert.Equal(expected, YouTubePacing.IsYouTube(url));
        }
    }
}
