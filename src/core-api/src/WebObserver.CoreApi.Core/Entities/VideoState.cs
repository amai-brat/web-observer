namespace WebObserver.CoreApi.Core.Entities;

/// <summary>
/// Состояние ролика YouTube.
/// </summary>
public class VideoState
{
    /// <summary>
    /// Идентификатор состояния.
    /// </summary>
    public Guid Id { get; init; } = Guid.CreateVersion7();

    /// <summary>
    /// Момент сохранения состояния.
    /// </summary>
    public DateTimeOffset SavedAt { get; init; } = DateTimeOffset.UtcNow;

    /// <summary>
    /// Идентификатор ролика YouTube.
    /// </summary>
    public required string VideoId { get; init; }

    /// <summary>
    /// Название ролика.
    /// </summary>
    public required string Title { get; init; }

    /// <summary>
    /// Описание ролика.
    /// </summary>
    public required string Description { get; init; }

    /// <summary>
    /// URL миниатюры ролика.
    /// </summary>
    public required string ThumbnailUrl { get; init; }

    /// <summary>
    /// Момент публикации ролика.
    /// </summary>
    public DateTimeOffset? PublishedAt { get; init; }

    /// <summary>
    /// Название канала владельца ролика.
    /// </summary>
    public string? VideoOwnerChannelTitle { get; init; }

    /// <summary>
    /// Статус доступности ролика. Значения <c>private</c> и
    /// <c>privacyStatusUnspecified</c> означают, что ролик недоступен.
    /// </summary>
    public required string Status { get; init; }
}
