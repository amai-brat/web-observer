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
    public required string Sha256Sum { get; set; }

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
    public required bool ContentChanged { get; set; }

    public required string? EtagChangedFrom { get; set; }

    public required string? EtagChangedTo { get; set; }

    public required string? Sha256ChangedFrom { get; set; }

    public required string? Sha256ChangedTo { get; set; }
}
