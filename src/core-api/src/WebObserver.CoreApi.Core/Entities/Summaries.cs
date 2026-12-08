using System.Text.Json.Serialization;

namespace WebObserver.CoreApi.Core.Entities;

/// <summary>
/// Базовый класс краткой сводки снапшота, сериализуемой в jsonb.
/// </summary>
[JsonPolymorphic(TypeDiscriminatorPropertyName = "$type")]
[JsonDerivedType(typeof(FileSnapshotSummary), "file")]
public abstract class SnapshotSummary
{
}

/// <summary>
/// Сводка снапшота файла.
/// </summary>
public class FileSnapshotSummary : SnapshotSummary
{
    /// <summary>
    /// SHA-256 хэш содержимого файла.
    /// </summary>
    public required string Sha256Sum { get; set; }

    /// <summary>
    /// Размер файла в байтах.
    /// </summary>
    public required long Length { get; set; }
}

/// <summary>
/// Базовый класс краткой сводки diff, сериализуемой в jsonb.
/// </summary>
[JsonPolymorphic(TypeDiscriminatorPropertyName = "$type")]
[JsonDerivedType(typeof(FileDiffSummary), "file")]
public abstract class DiffSummary
{
}

/// <summary>
/// Сводка diff файлов.
/// </summary>
public class FileDiffSummary : DiffSummary
{
    /// <summary>
    /// Признак изменения содержимого файла.
    /// </summary>
    public required bool ContentChanged { get; set; }
}

/// <summary>
/// Базовый класс полного содержимого diff, сериализуемого в jsonb.
/// </summary>
[JsonPolymorphic(TypeDiscriminatorPropertyName = "$type")]
[JsonDerivedType(typeof(FileDiffPayload), "file")]
public abstract class DiffPayload
{
}

/// <summary>
/// Полное содержимое diff файлов.
/// </summary>
public class FileDiffPayload : DiffPayload
{
    /// <summary>
    /// Признак изменения содержимого файла.
    /// </summary>
    public required bool ContentChanged { get; set; }

    /// <summary>
    /// ETag файла до изменения.
    /// </summary>
    public required string? EtagChangedFrom { get; set; }

    /// <summary>
    /// ETag файла после изменения.
    /// </summary>
    public required string? EtagChangedTo { get; set; }

    /// <summary>
    /// SHA-256 хэш файла до изменения.
    /// </summary>
    public required string? Sha256ChangedFrom { get; set; }

    /// <summary>
    /// SHA-256 хэш файла после изменения.
    /// </summary>
    public required string? Sha256ChangedTo { get; set; }
}
