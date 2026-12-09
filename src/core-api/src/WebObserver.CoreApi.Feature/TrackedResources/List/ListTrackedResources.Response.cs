namespace WebObserver.CoreApi.Feature.TrackedResources.List;

/// <summary>
/// Элемент списка отслеживаемых ресурсов.
/// </summary>
public record TrackedResourceListItem
{
    /// <summary>
    /// Идентификатор ресурса.
    /// </summary>
    public required Guid Id { get; init; }

    /// <summary>
    /// Идентификатор шаблона.
    /// </summary>
    public required int TemplateId { get; init; }

    /// <summary>
    /// Cron-выражение расписания наблюдений.
    /// </summary>
    public required string CronExpression { get; init; }

    /// <summary>
    /// Дата и время начала отслеживания.
    /// </summary>
    public required DateTimeOffset StartedAt { get; init; }

    /// <summary>
    /// Дата и время завершения отслеживания.
    /// </summary>
    public DateTimeOffset? EndedAt { get; init; }

    /// <summary>
    /// Дата и время последнего изменения ресурса.
    /// </summary>
    public DateTimeOffset? LastChangeAt { get; init; }
    
    /// <summary>
    /// Дата и время последнего наблюдения.
    /// </summary>
    public DateTimeOffset? LastObservationAt { get; init; }

    /// <summary>
    /// Дата и время следующего планового наблюдения.
    /// </summary>
    public DateTimeOffset? NextRunAt { get; init; }
}

/// <summary>
/// Страница списка отслеживаемых ресурсов.
/// </summary>
public record ListTrackedResourcesResponse
{
    /// <summary>
    /// Элементы текущей страницы.
    /// </summary>
    public required IReadOnlyList<TrackedResourceListItem> Items { get; init; }

    /// <summary>
    /// Номер страницы, начиная с 1.
    /// </summary>
    public required int Page { get; init; }

    /// <summary>
    /// Размер страницы.
    /// </summary>
    public required int PageSize { get; init; }

    /// <summary>
    /// Общее количество ресурсов.
    /// </summary>
    public required int TotalCount { get; init; }
}
