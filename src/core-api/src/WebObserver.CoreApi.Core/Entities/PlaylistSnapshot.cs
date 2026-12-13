using WebObserver.CoreApi.Core.Abstractions;

namespace WebObserver.CoreApi.Core.Entities;

/// <summary>
/// Снапшот плейлиста YouTube: информация о роликах плейлиста на момент наблюдения.
/// </summary>
public class PlaylistSnapshot : ISnapshot
{
    /// <inheritdoc/>
    public Guid ObservationId { get; init; }

    /// <inheritdoc/>
    public Observation? Observation { get; init; }

    /// <summary>
    /// Ролики плейлиста в порядке, в котором они были получены.
    /// </summary>
    public ICollection<PlaylistSnapshotVideo> Videos { get; init; } =
        new List<PlaylistSnapshotVideo>();
}
