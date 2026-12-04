using Akusiap.Application.Common;

namespace Akusiap.UnitTests.Application;

/// <summary>CF-01 (D-147): the job schedules the Worker's cron ticks are matched against.</summary>
public sealed class CronScheduleTests
{
    private static DateTime Utc(int day, int hour, int minute) => new(2026, 12, day, hour, minute, 0, DateTimeKind.Utc);

    [Theory]
    [InlineData("*/5 * * * *", 10, true)]
    [InlineData("*/5 * * * *", 11, false)]
    [InlineData("*/15 * * * *", 45, true)]
    [InlineData("5 * * * *", 5, true)]
    [InlineData("5 * * * *", 6, false)]
    [InlineData("0,30 * * * *", 30, true)]
    [InlineData("10-20/5 * * * *", 15, true)]
    [InlineData("10-20/5 * * * *", 25, false)]
    public void Minutes_match_steps_lists_and_ranges(string cron, int minute, bool expected) =>
        Assert.Equal(expected, CronSchedule.Parse(cron).Matches(Utc(4, 3, minute)));

    [Fact]
    public void A_daily_job_fires_once_in_the_window_that_contains_its_minute()
    {
        var expireAccess = CronSchedule.Parse("5 17 * * *"); // 00:05 WIB

        Assert.Equal(Utc(4, 17, 5), expireAccess.LastFiring(Utc(4, 17, 0), Utc(4, 17, 5)));
        Assert.Null(expireAccess.LastFiring(Utc(4, 17, 5), Utc(4, 17, 10)));
        Assert.Null(expireAccess.LastFiring(Utc(4, 16, 55), Utc(4, 17, 0)));
    }

    [Fact]
    public void A_late_tick_still_finds_the_latest_firing_in_its_window()
    {
        var sweep = CronSchedule.Parse("*/5 * * * *");

        // The tick arrived 40 seconds late; the 10:05 firing still belongs to it.
        Assert.Equal(Utc(4, 10, 5), sweep.LastFiring(Utc(4, 10, 0).AddSeconds(40), Utc(4, 10, 5).AddSeconds(40)));
    }

    [Fact]
    public void Restricted_day_of_month_and_weekday_match_either_as_in_cron()
    {
        var schedule = CronSchedule.Parse("0 0 1 * 1"); // the 1st, or any Monday

        Assert.True(schedule.Matches(Utc(1, 0, 0)));  // Tuesday 1 Dec
        Assert.True(schedule.Matches(Utc(7, 0, 0)));  // Monday 7 Dec
        Assert.False(schedule.Matches(Utc(8, 0, 0))); // Tuesday 8 Dec
    }

    [Theory]
    [InlineData("* * * *")]
    [InlineData("60 * * * *")]
    [InlineData("*/0 * * * *")]
    [InlineData("a * * * *")]
    public void Bad_expressions_are_refused(string cron) =>
        Assert.Throws<FormatException>(() => CronSchedule.Parse(cron));
}
