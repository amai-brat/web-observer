namespace WebObserver.CoreApi.Feature.TrackedResources.Create;

/// <summary>
/// Ответ на создание отслеживаемого ресурса.
/// </summary>
public record CreateTrackedResourceResponse
{
    /// <summary>
    /// Идентификатор созданного ресурса.
    /// </summary>
    public required Guid Id { get; init; }
}
