using WebObserver.CoreApi.Core.Entities;

namespace WebObserver.CoreApi.Core.Abstractions.Repositories;

/// <summary>
/// Репозиторий чтения наблюдений.
/// </summary>
public interface IObservationReadRepository
{
    /// <summary>
    /// Получить страницу наблюдений отслеживаемого ресурса.
    /// </summary>
    /// <param name="trackedResourceId">Идентификатор отслеживаемого ресурса.</param>
    /// <param name="page">Номер страницы, начиная с 1.</param>
    /// <param name="pageSize">Размер страницы.</param>
    /// <param name="cancellationToken">Токен отмены операции.</param>
    /// <returns>Страница наблюдений ресурса.</returns>
    Task<PagedResult<Observation>> GetPageForTrackedResourceAsync(Guid trackedResourceId, int page, int pageSize, CancellationToken cancellationToken = default);
}
