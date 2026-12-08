using WebObserver.CoreApi.Core.Entities;

namespace WebObserver.CoreApi.Feature.Observations.GetDiff;

/// <summary>
/// Ответ с diff наблюдения.
/// </summary>
public record GetDiffResponse
{
    /// <summary>
    /// Идентификатор наблюдения, для которого возвращается diff.
    /// </summary>
    public required Guid ObservationId { get; init; }

    /// <summary>
    /// Идентификатор предыдущего наблюдения.
    /// </summary>
    public required Guid FirstObservationId { get; init; }

    /// <summary>
    /// Полезная нагрузка diff.
    /// </summary>
    public required DiffPayload Payload { get; init; }
}
