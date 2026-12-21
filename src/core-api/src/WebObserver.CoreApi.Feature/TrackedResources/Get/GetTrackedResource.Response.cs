using System.Text.Json.Serialization;
using WebObserver.CoreApi.Core.Entities;

namespace WebObserver.CoreApi.Feature.TrackedResources.Get;

/// <summary>
/// Базовый полиморфный ответ с отслеживаемым ресурсом.
/// </summary>
[JsonPolymorphic(TypeDiscriminatorPropertyName = "$type")]
[JsonDerivedType(typeof(FileGetTrackedResourceResponse), "file")]
[JsonDerivedType(typeof(YoutubePlaylistGetTrackedResourceResponse), "youtube_playlist")]
[JsonDerivedType(typeof(HtmlElementGetTrackedResourceResponse), "html_element")]
public abstract class GetTrackedResourceResponse
{
    /// <summary>
    /// Идентификатор ресурса.
    /// </summary>
    public required Guid Id { get; init; }

    /// <summary>
    /// Идентификатор шаблона.
    /// </summary>
    public required int TemplateId { get; init; }

    /// <summary>
    /// Cron-выражение расписания наблюдений.
    /// </summary>
    public required string CronExpression { get; init; }

    /// <summary>
    /// Дата и время начала отслеживания.
    /// </summary>
    public required DateTimeOffset StartedAt { get; init; }

    /// <summary>
    /// Дата и время завершения отслеживания.
    /// </summary>
    public DateTimeOffset? EndedAt { get; init; }

    /// <summary>
    /// Дата и время последнего изменения ресурса.
    /// </summary>
    public DateTimeOffset? LastChangeAt { get; init; }

    /// <summary>
    /// Дата и время последнего наблюдения.
    /// </summary>
    public DateTimeOffset? LastObservationAt { get; init; }

    /// <summary>
    /// Дата и время следующего планового наблюдения.
    /// </summary>
    public DateTimeOffset? NextRunAt { get; init; }

    /// <summary>
    /// Сохранять ли снапшоты в S3.
    /// </summary>
    public bool? SaveToStorage { get; init; }
}

/// <summary>
/// Ответ с отслеживанием файла в интернете.
/// </summary>
public class FileGetTrackedResourceResponse : GetTrackedResourceResponse
{
    /// <summary>
    /// URL отслеживаемого файла.
    /// </summary>
    public required string FileUrl { get; init; }
}

/// <summary>
/// Ответ с отслеживанием плейлиста YouTube.
/// </summary>
public class YoutubePlaylistGetTrackedResourceResponse : GetTrackedResourceResponse
{
    /// <summary>
    /// URL отслеживаемого плейлиста.
    /// </summary>
    public required string PlaylistUrl { get; init; }

    /// <summary>
    /// Название плейлиста, полученное коллектором. Null, пока наблюдения не было.
    /// </summary>
    public string? PlaylistName { get; init; }

    /// <summary>
    /// Недоступные ролики плейлиста вместе с сохранённым и текущим вариантами.
    /// </summary>
    public required IReadOnlyList<PlaylistUnavailableVideoResponse> UnavailableVideos { get; init; }
}

/// <summary>
/// Ответ с отслеживанием элемента HTML-страницы.
/// </summary>
public class HtmlElementGetTrackedResourceResponse : GetTrackedResourceResponse
{
    /// <summary>
    /// URL страницы, на которой находится элемент.
    /// </summary>
    public required string PageUrl { get; init; }

    /// <summary>
    /// XPath-выражение, указывающее на элемент.
    /// </summary>
    public required string XPath { get; init; }
}

/// <summary>
/// Недоступный ролик плейлиста.
/// </summary>
public record PlaylistUnavailableVideoResponse
{
    /// <summary>
    /// Идентификатор ролика YouTube.
    /// </summary>
    public required string VideoId { get; init; }

    /// <summary>
    /// Сохранённый вариант ролика до того, как он стал недоступным.
    /// Null, если ролик был недоступен уже в начале отслеживания и сохранённого варианта нет.
    /// </summary>
    public VideoState? SavedVideoState { get; init; }

    /// <summary>
    /// Текущий (недоступный) вариант ролика.
    /// </summary>
    public required VideoState CurrentVideoState { get; init; }
}
