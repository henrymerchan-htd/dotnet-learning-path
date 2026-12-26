using System.Globalization;
using Library.Application.Common;

namespace Library.Application.UnitTests.Common;

// Day 14 Step 8: "how long until the next 02:00 UTC?" A pure function → plain unit tests.
public class DailyScheduleTests
{
    private static readonly TimeOnly TwoAm = new(2, 0);

    [Theory]
    [InlineData("2026-12-25T01:00:00Z", 3600)]          // 1 hour before → today at 02:00
    [InlineData("2026-12-25T01:59:59Z", 1)]   // 1 second before
    [InlineData("2026-12-25T02:00:00Z", 86400)]         // exactly at 02:00 → TOMORROW (it just ran)
    [InlineData("2026-12-25T03:00:00Z", 82800)]         // after → tomorrow
    [InlineData("2026-12-31T23:00:00Z", 10800)]          // across midnight AND the year
    public void DelayUntilNext_ReturnsTheTimeUntilTheNextRun(string now, int expectedSeconds)
    {
        TimeSpan delay = DailySchedule.DelayUntilNext(DateTimeOffset.Parse(now, CultureInfo.InvariantCulture), TwoAm);

        Assert.Equal(TimeSpan.FromSeconds(expectedSeconds), delay);
    }

    [Fact]
    public void DelayUntilNext_NowWithAnOffset_IsConvertedToUtcFirst()
    {
        // 21:00 in Bogotá (UTC-5) = 02:00 UTC → exactly at the time → tomorrow.
        var bogota = new DateTimeOffset(2026, 12, 25, 21, 0, 0, TimeSpan.FromHours(-5));

        Assert.Equal(TimeSpan.FromHours(24), DailySchedule.DelayUntilNext(bogota, TwoAm));
    }
}
