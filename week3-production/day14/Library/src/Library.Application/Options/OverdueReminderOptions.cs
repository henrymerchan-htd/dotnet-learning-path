namespace Library.Application.Options;

// Day 14: settings for the nightly overdue-reminder job ("OverdueReminders" in appsettings).
public class OverdueReminderOptions
{
    public const string SectionName = "OverdueReminders";

    // false = the job never runs (the integration tests turn it off).
    public bool Enabled { get; set; } = true;

    // The time of day it runs, in UTC. "02:00" = every night at 2 AM UTC.
    public TimeOnly RunAtUtc { get; set; } = new(2, 0);

    // Also run once right after the app starts (handy in Development, so you see it work).
    public bool RunOnStartup { get; set; }

    // How many loans to load per round trip (keeps memory small if there are thousands).
    public int BatchSize { get; set; } = 100;
}
