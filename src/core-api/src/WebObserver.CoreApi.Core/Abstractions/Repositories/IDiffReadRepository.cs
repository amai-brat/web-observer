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
    /// <param name="cancellationToken">Токен отмены операции.</param>
    /// <returns>Дифф или null.</returns>
    Task<Diff?> GetByObservationAsync(Guid observationId, CancellationToken cancellationToken = default);
}
