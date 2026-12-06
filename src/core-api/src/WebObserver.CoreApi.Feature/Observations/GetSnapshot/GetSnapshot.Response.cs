namespace WebObserver.CoreApi.Feature.Observations.GetSnapshot;

/// <summary>
/// Ответ со снимком наблюдения.
/// </summary>
public class GetSnapshotResponse
{
    /// <summary>
    /// Идентификатор наблюдения.
    /// </summary>
    public Guid ObservationId { get; init; }

    /// <summary>
    /// Момент времени наблюдения.
    /// </summary>
    public DateTimeOffset OccuredAt { get; init; }

    /// <summary>
    /// ETag снимка.
    /// </summary>
    public string? Etag { get; init; }

    /// <summary>
    /// SHA-256 сумма содержимого.
    /// </summary>
    public string Sha256Sum { get; init; } = string.Empty;

    /// <summary>
    /// Размер содержимого в байтах.
    /// </summary>
    public long Length { get; init; }

    /// <summary>
    /// Содержимое снимка в base64.
    /// </summary>
    public string ContentBase64 { get; init; } = string.Empty;
}
