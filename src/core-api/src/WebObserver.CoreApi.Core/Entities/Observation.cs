namespace WebObserver.CoreApi.Core.Entities;

/// <summary>
/// Результат одного наблюдения за отслеживаемым ресурсом.
/// </summary>
public class Observation
{
    /// <summary>
    /// Идентификатор наблюдения.
    /// </summary>
    public Guid Id { get; init; } = Guid.CreateVersion7();

    /// <summary>
    /// Идентификатор отслеживаемого ресурса.
    /// </summary>
    public Guid TrackedResourceId { get; init; }

    /// <summary>
    /// Отслеживаемый ресурс.
    /// </summary>
    public TrackedResource? TrackedResource { get; init; }

    /// <summary>
    /// Момент выполнения наблюдения.
    /// </summary>
    public DateTimeOffset OccuredAt { get; init; } = DateTimeOffset.UtcNow;

    /// <summary>
    /// Краткая сводка снапшота, сохраняемая в jsonb.
    /// </summary>
    public required SnapshotSummary SnapshotSummary { get; set; }

    /// <summary>
    /// Краткая сводка diff с предыдущим снапшотом, если он есть.
    /// </summary>
    public DiffSummary? DiffSummary { get; set; }
}
