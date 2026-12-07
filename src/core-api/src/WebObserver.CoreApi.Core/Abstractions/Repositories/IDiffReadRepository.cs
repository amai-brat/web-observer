using WebObserver.CoreApi.Core.Entities;

namespace WebObserver.CoreApi.Core.Abstractions.Repositories;

/// <summary>
/// Репозиторий чтения диффов.
/// </summary>
public interface IDiffReadRepository
{
    /// <summary>
    /// Получить дифф наблюдения.
    /// </summary>
    /// <param name="observationId">Идентификатор наблюдения.</param>
    /// <param name="trackedResourceId">Идентификатор наблюдаемого ресурса.</param>
    /// <param name="cancellationToken">Токен отмены операции.</param>
    /// <returns>Дифф или null.</returns>
    Task<Diff?> GetForObservationAsync(Guid observationId, Guid trackedResourceId, CancellationToken cancellationToken = default);
}
