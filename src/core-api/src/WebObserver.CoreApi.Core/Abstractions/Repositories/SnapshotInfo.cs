namespace WebObserver.CoreApi.Core.Abstractions.Repositories;

/// <summary>
/// Метаданные снимка файла вместе с временем наблюдения.
/// </summary>
public sealed class SnapshotInfo
{
    /// <summary>
    /// Идентификатор наблюдения.
    /// </summary>
    public required Guid ObservationId { get; init; }

    /// <summary>
    /// Момент выполнения наблюдения.
    /// </summary>
    public required DateTimeOffset OccuredAt { get; init; }

    /// <summary>
    /// ETag файла.
    /// </summary>
    public string? Etag { get; init; }

    /// <summary>
    /// SHA-256 хэш содержимого файла.
    /// </summary>
    public required string Sha256Sum { get; init; }

    /// <summary>
    /// Размер файла в байтах.
    /// </summary>
    public required long Length { get; init; }

    /// <summary>
    /// Ключ объекта в S3-хранилище. Null, если содержимое не сохранялось.
    /// </summary>
    public string? ObjectKey { get; init; }
}
