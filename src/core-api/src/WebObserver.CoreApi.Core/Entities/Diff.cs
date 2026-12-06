namespace WebObserver.CoreApi.Core.Entities;

/// <summary>
/// Diff между двумя снапшотами наблюдений.
/// </summary>
public class Diff
{
    public Guid FirstObservationId { get; init; }

    public Observation? FirstObservation { get; init; }

    public Guid SecondObservationId { get; init; }

    public Observation? SecondObservation { get; init; }

    /// <summary>
    /// Полное содержимое diff, сохраняемое в jsonb.
    /// </summary>
    public required DiffPayload Payload { get; set; }
}
