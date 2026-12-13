namespace WebObserver.CoreApi.Core.Entities;

/// <summary>
/// Ролик в снапшоте плейлиста.
/// </summary>
public class PlaylistSnapshotVideo
{
    /// <summary>
    /// Идентификатор наблюдения, к которому относится снапшот.
    /// </summary>
    public Guid ObservationId { get; init; }

    /// <summary>
    /// Снапшот плейлиста.
    /// </summary>
    public PlaylistSnapshot? Snapshot { get; init; }

    /// <summary>
    /// Позиция ролика в плейлисте.
    /// </summary>
    public int Position { get; init; }

    /// <summary>
    /// Идентификатор сохранённого состояния ролика.
    /// </summary>
    public Guid VideoStateId { get; init; }

    /// <summary>
    /// Сохранённое состояние ролика.
    /// </summary>
    public VideoState? VideoState { get; init; }
}
