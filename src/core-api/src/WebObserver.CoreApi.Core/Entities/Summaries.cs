using System.Text.Json.Serialization;

namespace WebObserver.CoreApi.Core.Entities;

/// <summary>
/// Базовый класс краткой сводки снапшота, сериализуемой в jsonb.
/// </summary>
[JsonPolymorphic(TypeDiscriminatorPropertyName = "$type")]
[JsonDerivedType(typeof(FileSnapshotSummary), "file")]
[JsonDerivedType(typeof(PlaylistSnapshotSummary), "youtube_playlist")]
[JsonDerivedType(typeof(HtmlElementSnapshotSummary), "html_element")]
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
/// Сводка снапшота плейлиста YouTube.
/// </summary>
public class PlaylistSnapshotSummary : SnapshotSummary
{
    /// <summary>
    /// Количество роликов в плейлисте.
    /// </summary>
    public required int VideoCount { get; set; }

    /// <summary>
    /// Количество недоступных роликов в плейлисте.
    /// </summary>
    public required int UnavailableVideoCount { get; set; }
}

/// <summary>
/// Сводка снапшота элемента HTML-страницы.
/// </summary>
public class HtmlElementSnapshotSummary : SnapshotSummary
{
    /// <summary>
    /// Найден ли элемент на странице.
    /// </summary>
    public required bool Found { get; set; }

    /// <summary>
    /// Начало текстового содержимого элемента. Null, если элемент не найден.
    /// </summary>
    public string? TextPreview { get; set; }
}

/// <summary>
/// Базовый класс краткой сводки diff, сериализуемой в jsonb.
/// </summary>
[JsonPolymorphic(TypeDiscriminatorPropertyName = "$type")]
[JsonDerivedType(typeof(FileDiffSummary), "file")]
[JsonDerivedType(typeof(PlaylistDiffSummary), "youtube_playlist")]
[JsonDerivedType(typeof(HtmlElementDiffSummary), "html_element")]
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
/// Сводка diff плейлиста YouTube.
/// </summary>
public class PlaylistDiffSummary : DiffSummary
{
    /// <summary>
    /// Количество добавленных роликов.
    /// </summary>
    public required int Added { get; set; }

    /// <summary>
    /// Количество удалённых роликов.
    /// </summary>
    public required int Removed { get; set; }

    /// <summary>
    /// Количество изменённых роликов.
    /// </summary>
    public required int Changed { get; set; }

    /// <summary>
    /// Количество роликов, ставших недоступными.
    /// </summary>
    public required int Unavailable { get; set; }
}

/// <summary>
/// Сводка diff элемента HTML-страницы.
/// </summary>
public class HtmlElementDiffSummary : DiffSummary
{
    /// <summary>
    /// Признак изменения текста элемента без учёта пробельных символов.
    /// False означает, что изменилась только разметка.
    /// </summary>
    public required bool TextChanged { get; set; }

    /// <summary>
    /// Признак того, что элемент появился на странице или исчез с неё.
    /// </summary>
    public required bool FoundChanged { get; set; }
}

/// <summary>
/// Базовый класс полного содержимого diff, сериализуемого в jsonb.
/// </summary>
[JsonPolymorphic(TypeDiscriminatorPropertyName = "$type")]
[JsonDerivedType(typeof(FileDiffPayload), "file")]
[JsonDerivedType(typeof(PlaylistDiffPayload), "youtube_playlist")]
[JsonDerivedType(typeof(HtmlElementDiffPayload), "html_element")]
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

/// <summary>
/// Полное содержимое diff плейлиста YouTube.
/// </summary>
public class PlaylistDiffPayload : DiffPayload
{
    /// <summary>
    /// Добавленные ролики.
    /// </summary>
    public IReadOnlyList<VideoState> Added { get; set; } = [];

    /// <summary>
    /// Удалённые ролики.
    /// </summary>
    public IReadOnlyList<VideoState> Removed { get; set; } = [];

    /// <summary>
    /// Изменённые ролики вместе с сохранённым прошлым вариантом.
    /// </summary>
    public IReadOnlyList<PlaylistChangedVideo> Changed { get; set; } = [];

    /// <summary>
    /// Ролики, ставшие недоступными, вместе с сохранённым прошлым вариантом.
    /// </summary>
    public IReadOnlyList<PlaylistUnavailableChange> Unavailable { get; set; } = [];
}

/// <summary>
/// Изменённый ролик плейлиста.
/// </summary>
public class PlaylistChangedVideo
{
    /// <summary>
    /// Состояние ролика до изменения.
    /// </summary>
    public required VideoState Previous { get; set; }

    /// <summary>
    /// Состояние ролика после изменения.
    /// </summary>
    public required VideoState Current { get; set; }
}

/// <summary>
/// Ролик плейлиста, ставший недоступным.
/// </summary>
public class PlaylistUnavailableChange
{
    /// <summary>
    /// Сохранённый вариант ролика до того, как он стал недоступным.
    /// Null, если ролик был недоступен уже в начале отслеживания плейлиста.
    /// </summary>
    public VideoState? Saved { get; set; }

    /// <summary>
    /// Текущее (недоступное) состояние ролика.
    /// </summary>
    public required VideoState Current { get; set; }
}

/// <summary>
/// Полное содержимое diff элемента HTML-страницы.
/// </summary>
public class HtmlElementDiffPayload : DiffPayload
{
    /// <summary>
    /// Признак изменения текста элемента без учёта пробельных символов.
    /// </summary>
    public required bool TextChanged { get; set; }

    /// <summary>
    /// Содержимое элемента до изменения. Null, если элемент не был найден.
    /// </summary>
    public HtmlElementContent? Previous { get; set; }

    /// <summary>
    /// Содержимое элемента после изменения. Null, если элемент не найден.
    /// </summary>
    public HtmlElementContent? Current { get; set; }
}

/// <summary>
/// Содержимое элемента HTML-страницы.
/// </summary>
public class HtmlElementContent
{
    /// <summary>
    /// Разметка внутри элемента.
    /// </summary>
    public required string InnerHtml { get; set; }

    /// <summary>
    /// Разметка элемента вместе с его тегом.
    /// </summary>
    public required string OuterHtml { get; set; }

    /// <summary>
    /// Текстовое содержимое элемента.
    /// </summary>
    public required string TextContent { get; set; }
}
