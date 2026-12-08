using WebObserver.CoreApi.Core.Entities;

namespace WebObserver.CoreApi.Feature.Observations.List;

/// <summary>
/// Элемент списка наблюдений.
/// </summary>
public record ObservationListItem
{
    /// <summary>
    /// Идентификатор наблюдения.
    /// </summary>
    public required Guid Id { get; init; }

    /// <summary>
    /// Дата и время наблюдения.
    /// </summary>
    public required DateTimeOffset OccuredAt { get; init; }

    /// <summary>
    /// Краткая информация о снимке.
    /// </summary>
    public required SnapshotSummary SnapshotSummary { get; init; }

    /// <summary>
    /// Краткая информация о diff с предыдущим наблюдением.
    /// </summary>
    public DiffSummary? DiffSummary { get; init; }
}

/// <summary>
/// Страница списка наблюдений.
/// </summary>
public record ListObservationsResponse
{
    /// <summary>
    /// Элементы текущей страницы.
    /// </summary>
    public required IReadOnlyList<ObservationListItem> Items { get; init; }

    /// <summary>
    /// Номер страницы, начиная с 1.
    /// </summary>
    public required int Page { get; init; }

    /// <summary>
    /// Размер страницы.
    /// </summary>
    public required int PageSize { get; init; }

    /// <summary>
    /// Общее количество наблюдений.
    /// </summary>
    public required int TotalCount { get; init; }
}
