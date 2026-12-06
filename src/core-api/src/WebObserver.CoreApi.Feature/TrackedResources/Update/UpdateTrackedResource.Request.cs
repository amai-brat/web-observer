namespace WebObserver.CoreApi.Feature.TrackedResources.Update;

/// <summary>
/// Запрос обновления расписания отслеживаемого ресурса.
/// </summary>
public record UpdateTrackedResourceRequest
{
    /// <summary>
    /// Новое cron-выражение расписания наблюдений.
    /// </summary>
    public required string CronExpression { get; init; }
}
