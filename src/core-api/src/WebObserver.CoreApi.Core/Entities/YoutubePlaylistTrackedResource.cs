namespace WebObserver.CoreApi.Core.Entities;

/// <summary>
/// Отслеживание плейлиста YouTube.
/// </summary>
public class YoutubePlaylistTrackedResource : TrackedResource
{
    /// <summary>
    /// URL отслеживаемого плейлиста.
    /// </summary>
    public required string PlaylistUrl { get; set; }

    /// <summary>
    /// Название плейлиста, полученное коллектором из YouTube.
    /// </summary>
    public string? PlaylistName { get; set; }

    /// <summary>
    /// Ролики плейлиста, ставшие недоступными, вместе с сохранённым и текущим состоянием.
    /// </summary>
    public ICollection<PlaylistUnavailableVideo> UnavailableVideos { get; init; } =
        new List<PlaylistUnavailableVideo>();
}
