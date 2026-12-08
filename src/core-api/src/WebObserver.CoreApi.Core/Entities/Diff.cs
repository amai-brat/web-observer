namespace WebObserver.CoreApi.Core.Entities;

/// <summary>
/// Diff между двумя снапшотами наблюдений.
/// </summary>
public class Diff
{
    /// <summary>
    /// Идентификатор первого наблюдения.
    /// </summary>
    public Guid FirstObservationId { get; init; }

    /// <summary>
    /// Первое наблюдение.
    /// </summary>
    public Observation? FirstObservation { get; init; }

    /// <summary>
    /// Идентификатор второго наблюдения.
    /// </summary>
    public Guid SecondObservationId { get; init; }

    /// <summary>
    /// Второе наблюдение.
    /// </summary>
    public Observation? SecondObservation { get; init; }

    /// <summary>
    /// Полное содержимое diff, сохраняемое в jsonb.
    /// </summary>
    public required DiffPayload Payload { get; set; }
}
