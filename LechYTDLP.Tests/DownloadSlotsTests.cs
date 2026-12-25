using LechYTDLP.Core;

namespace LechYTDLP.Tests;

public class DownloadSlotsTests
{
    [Theory]
    [InlineData(0, 3, false)]
    [InlineData(2, 3, false)]
    [InlineData(3, 3, true)]
    [InlineData(5, 3, true)] // The limit was lowered while downloads were running.
    [InlineData(1, 1, true)]
    public void IsFull(int running, int limit, bool expected) =>
        Assert.Equal(expected, DownloadSlots.IsFull(running, limit));
}
