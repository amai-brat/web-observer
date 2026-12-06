namespace WebObserver.CoreApi.Core.Entities;

/// <summary>
/// Снапшот файла. Содержимое хранится в S3, здесь — только метаданные.
/// </summary>
public class FileSnapshot
{
    /// <summary>
    /// Идентификатор наблюдения, к которому относится снапшот.
    /// </summary>
    public Guid ObservationId { get; init; }

    /// <summary>
    /// Наблюдение, к которому относится снапшот.
    /// </summary>
    public Observation? Observation { get; init; }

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
    /// Ключ объекта в S3-хранилище.
    /// </summary>
    public required string ObjectKey { get; init; }
}
