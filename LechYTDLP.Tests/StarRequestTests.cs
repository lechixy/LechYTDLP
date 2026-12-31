using LechYTDLP.Core;

namespace LechYTDLP.Tests;

public class StarRequestTests
{
    [Fact]
    public void AsksOnceAfterThreeDaysOfUse()
    {
        var monday = new DateOnly(2027, 1, 4);
        var state = (Days: 0, LastDay: 0);

        // Several starts on one day count once, and days without a start don't count.
        foreach (var day in (int[])[0, 0, 0, 1])
        {
            state = StarRequest.RecordDay(state.Days, state.LastDay, monday.AddDays(day));
            Assert.False(StarRequest.IsDue(state.Days, asked: false));
        }

        state = StarRequest.RecordDay(state.Days, state.LastDay, monday.AddDays(31));
        Assert.True(StarRequest.IsDue(state.Days, asked: false));
        Assert.False(StarRequest.IsDue(state.Days, asked: true));
    }
}
