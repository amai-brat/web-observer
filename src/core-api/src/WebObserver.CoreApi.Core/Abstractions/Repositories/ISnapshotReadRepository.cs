namespace WebObserver.CoreApi.Core.Abstractions.Repositories;

/// <summary>
/// Репозиторий чтения снимков файлов.
/// </summary>
public interface ISnapshotReadRepository
{
    /// <summary>
    /// Получить метаданные снимка наблюдения отслеживаемого ресурса.
    /// </summary>
    /// <param name="observationId">Идентификатор наблюдения.</param>
    /// <param name="trackedResourceId">Идентификатор отслеживаемого ресурса.</param>
    /// <param name="cancellationToken">Токен отмены операции.</param>
    /// <returns>Метаданные снимка или null.</returns>
    Task<ISnapshot?> GetForObservationAsync(Guid observationId, Guid trackedResourceId, CancellationToken cancellationToken = default);
}
