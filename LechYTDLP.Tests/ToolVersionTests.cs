using LechYTDLP.Core;
using Xunit;

namespace LechYTDLP.Tests
{
    public class ToolVersionTests
    {
        [Theory]
        [InlineData("2026.12.12", "2026.08.19", true)]
        [InlineData("2026.12.12", "2026.12.12", false)]
        [InlineData("2026.12.12", "2027.01.03", false)] // updated by the user
        [InlineData("2026.12.12", "2026.12.12.232659", false)] // nightly
        [InlineData("2026.12.12", null, false)] // unknown file chosen by the user
        [InlineData("2026.12.12", "custom", false)]
        [InlineData(null, "2026.08.19", false)]
        public void IsNewer(string? packaged, string? installed, bool expected) =>
            Assert.Equal(expected, ToolVersion.IsNewer(packaged, installed));
    }
}
