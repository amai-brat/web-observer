namespace WebObserver.CoreApi.Core.Entities;

/// <summary>
/// Недоступный ролик отслеживаемого плейлиста.
/// </summary>
public class PlaylistUnavailableVideo
{
    /// <summary>
    /// Идентификатор записи.
    /// </summary>
    public Guid Id { get; init; } = Guid.CreateVersion7();

    /// <summary>
    /// Идентификатор отслеживаемого плейлиста.
    /// </summary>
    public Guid TrackedResourceId { get; init; }

    /// <summary>
    /// Отслеживаемый плейлист.
    /// </summary>
    public YoutubePlaylistTrackedResource? TrackedResource { get; init; }

    /// <summary>
    /// Идентификатор ролика YouTube.
    /// </summary>
    public required string VideoId { get; init; }

    /// <summary>
    /// Идентификатор сохранённого варианта ролика до того, как он стал недоступным.
    /// Null, если ролик был недоступен уже в начале отслеживания и сохранённого варианта нет.
    /// </summary>
    public Guid? SavedVideoStateId { get; init; }

    /// <summary>
    /// Сохранённый вариант ролика.
    /// </summary>
    public VideoState? SavedVideoState { get; init; }

    /// <summary>
    /// Идентификатор текущего (недоступного) варианта ролика.
    /// </summary>
    public Guid CurrentVideoStateId { get; init; }

    /// <summary>
    /// Текущий (недоступный) вариант ролика.
    /// </summary>
    public VideoState? CurrentVideoState { get; init; }
}
