using LechYTDLP.Core;
using Xunit;

namespace LechYTDLP.Tests
{
    public class OutputFolderArgTests
    {
        private const string Folder = "D:\\My videos";

        [Theory]
        [InlineData("-o \"%(title)s.%(ext)s\"", true)]
        [InlineData("--no-mtime --output=%(id)s.%(ext)s", true)]
        [InlineData("--output 'a b.%(ext)s'", true)]
        [InlineData("-o \"C:\\x\\%(id)s.%(ext)s\"", false)]
        [InlineData("--no-overwrites", false)]
        [InlineData("", false)]
        [InlineData(null, false)]
        public void Added_only_for_a_relative_output(string? customParams, bool added) =>
            Assert.Equal(added ? "-P \"D:/My videos\"" : null, OutputFolderArg.Build(customParams, Folder));
    }
}
