namespace Library.Application.Common;

// Day 14: "how long until the next 02:00 UTC?" A PURE function (no clock inside, the caller
// passes "now"), so it is trivial to unit test. (NestJS @Cron('0 2 * * *') hides this math.)
public static class DailySchedule
{
    public static TimeSpan DelayUntilNext(DateTimeOffset nowUtc, TimeOnly runAtUtc)
    {
        DateTimeOffset now = nowUtc.ToUniversalTime();
        DateTimeOffset today = new(now.Date.Add(runAtUtc.ToTimeSpan()), TimeSpan.Zero);

        // Already past today's time (or exactly on it) → tomorrow at the same time.
        DateTimeOffset next = today > now ? today : today.AddDays(1);
        return next - now;
    }
}
