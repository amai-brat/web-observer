namespace WebObserver.CoreApi.Core.Entities;

/// <summary>
/// Результат одного наблюдения за отслеживаемым ресурсом.
/// </summary>
public class Observation
{
    public Guid Id { get; init; } = Guid.CreateVersion7();

    public Guid TrackedResourceId { get; init; }

    public TrackedResource? TrackedResource { get; init; }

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
