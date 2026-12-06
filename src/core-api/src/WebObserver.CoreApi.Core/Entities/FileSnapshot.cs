namespace WebObserver.CoreApi.Core.Entities;

/// <summary>
/// Снапшот файла. Содержимое хранится в S3, здесь — только метаданные.
/// </summary>
public class FileSnapshot
{
    public Guid ObservationId { get; init; }

    public Observation? Observation { get; init; }

    public string? Etag { get; init; }

    public required string Sha256Sum { get; init; }

    public required long Length { get; init; }

    /// <summary>
    /// Ключ объекта в S3-хранилище.
    /// </summary>
    public required string ObjectKey { get; init; }
}
