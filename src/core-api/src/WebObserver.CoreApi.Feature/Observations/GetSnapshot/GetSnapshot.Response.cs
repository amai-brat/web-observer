using System.Text.Json.Serialization;
using WebObserver.CoreApi.Core.Entities;

namespace WebObserver.CoreApi.Feature.Observations.GetSnapshot;

/// <summary>
/// Базовый полиморфный ответ со снимком наблюдения.
/// </summary>
[JsonPolymorphic(TypeDiscriminatorPropertyName = "$type")]
[JsonDerivedType(typeof(FileGetSnapshotResponse), "file")]
[JsonDerivedType(typeof(PlaylistGetSnapshotResponse), "youtube_playlist")]
[JsonDerivedType(typeof(HtmlElementGetSnapshotResponse), "html_element")]
public abstract class GetSnapshotResponse
{
    /// <summary>
    /// Идентификатор наблюдения.
    /// </summary>
    public Guid ObservationId { get; init; }

    /// <summary>
    /// Момент времени наблюдения.
    /// </summary>
    public DateTimeOffset OccuredAt { get; init; }
}

/// <summary>
/// Ответ со снимком файла.
/// </summary>
public class FileGetSnapshotResponse : GetSnapshotResponse
{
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
    /// Ссылка на содержимое снимка.
    /// </summary>
    public string PresignedUrl { get; init; } = string.Empty;
}

/// <summary>
/// Ответ со снимком плейлиста YouTube.
/// </summary>
public class PlaylistGetSnapshotResponse : GetSnapshotResponse
{
    /// <summary>
    /// Ролики плейлиста на момент наблюдения.
    /// </summary>
    public required IReadOnlyList<VideoState> Videos { get; init; }
}

/// <summary>
/// Ответ со снимком элемента HTML-страницы.
/// </summary>
public class HtmlElementGetSnapshotResponse : GetSnapshotResponse
{
    /// <summary>
    /// Найден ли элемент на странице.
    /// </summary>
    public required bool Found { get; init; }

    /// <summary>
    /// Разметка внутри элемента. Null, если элемент не найден.
    /// </summary>
    public string? InnerHtml { get; init; }

    /// <summary>
    /// Разметка элемента вместе с его тегом. Null, если элемент не найден.
    /// </summary>
    public string? OuterHtml { get; init; }

    /// <summary>
    /// Текстовое содержимое элемента. Null, если элемент не найден.
    /// </summary>
    public string? TextContent { get; init; }
}
