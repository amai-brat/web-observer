using WebObserver.CoreApi.Feature.Scheduling;
using Xunit;

namespace WebObserver.CoreApi.Tests.Scheduling;

/// <summary>
/// Тесты вычисления ближайшего запуска по cron-выражению.
/// </summary>
public class CronScheduleTests
{
    [Fact]
    public void GetNextOccurrence_StandardCron_ReturnsNextMinuteSlot()
    {
        var from = new DateTimeOffset(2026, 1, 1, 12, 1, 0, TimeSpan.Zero);

        var next = CronSchedule.GetNextOccurrence("*/5 * * * *", from);

        Assert.Equal(new DateTimeOffset(2026, 1, 1, 12, 5, 0, TimeSpan.Zero), next);
    }

    [Fact]
    public void GetNextOccurrence_CronWithSeconds_ReturnsNextSecondSlot()
    {
        var from = new DateTimeOffset(2026, 1, 1, 12, 0, 5, TimeSpan.Zero);

        var next = CronSchedule.GetNextOccurrence("*/10 * * * * *", from);

        Assert.Equal(new DateTimeOffset(2026, 1, 1, 12, 0, 10, TimeSpan.Zero), next);
    }

    [Fact]
    public void GetNextOccurrence_InvalidCron_ReturnsNull()
    {
        var next = CronSchedule.GetNextOccurrence("not-a-cron", DateTimeOffset.UtcNow);

        Assert.Null(next);
    }
}
