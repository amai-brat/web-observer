using Cronos;

namespace WebObserver.CoreApi.Feature.Scheduling;

/// <summary>
/// Вычисление моментов запуска по cron-выражению.
/// </summary>
public static class CronSchedule
{
    /// <summary>
    /// Разобрать cron-выражение в стандартном формате (5 полей) или с секундами (6 полей).
    /// </summary>
    /// <param name="expression">Cron-выражение.</param>
    /// <returns>Разобранное выражение или null, если выражение некорректно.</returns>
    public static CronExpression? TryParse(string expression)
    {
        if (CronExpression.TryParse(expression, CronFormat.IncludeSeconds, out var withSeconds))
        {
            return withSeconds;
        }

        return CronExpression.TryParse(expression, CronFormat.Standard, out var standard)
            ? standard
            : null;
    }

    /// <summary>
    /// Вычислить ближайший момент запуска после указанного времени.
    /// </summary>
    /// <param name="expression">Cron-выражение.</param>
    /// <param name="from">Момент, после которого ищется запуск.</param>
    /// <returns>Ближайший момент запуска или null, если выражение некорректно.</returns>
    public static DateTimeOffset? GetNextOccurrence(string expression, DateTimeOffset from) =>
        TryParse(expression)?.GetNextOccurrence(from, TimeZoneInfo.Utc);

    /// <summary>
    /// Пересчитать ближайший момент запуска, сохраняя текущее значение при ошибке разбора.
    /// </summary>
    /// <param name="expression">Cron-выражение.</param>
    /// <param name="from">Момент, после которого ищется запуск.</param>
    /// <param name="fallback">Значение, используемое при ошибке разбора.</param>
    /// <returns>Ближайший момент запуска.</returns>
    public static DateTimeOffset? GetNextOccurrenceOrDefault(string expression, DateTimeOffset from, DateTimeOffset? fallback) =>
        GetNextOccurrence(expression, from) ?? fallback;
}
