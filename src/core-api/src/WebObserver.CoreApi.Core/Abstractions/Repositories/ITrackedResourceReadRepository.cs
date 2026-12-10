using WebObserver.CoreApi.Core.Entities;

namespace WebObserver.CoreApi.Core.Abstractions.Repositories;

/// <summary>
/// Репозиторий чтения отслеживаемых ресурсов.
/// </summary>
public interface ITrackedResourceReadRepository
{
    /// <summary>
    /// Получить отслеживаемый ресурс пользователя по идентификатору.
    /// </summary>
    /// <param name="id">Идентификатор ресурса.</param>
    /// <param name="userId">Идентификатор владельца.</param>
    /// <param name="cancellationToken">Токен отмены операции.</param>
    /// <returns>Найденный ресурс или null.</returns>
    Task<TrackedResource?> GetOwnedAsync(Guid id, Guid userId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Проверить существование ресурса у пользователя.
    /// </summary>
    /// <param name="id">Идентификатор ресурса.</param>
    /// <param name="userId">Идентификатор владельца.</param>
    /// <param name="cancellationToken">Токен отмены операции.</param>
    /// <returns>True, если ресурс существует и принадлежит пользователю.</returns>
    Task<bool> ExistsOwnedAsync(Guid id, Guid userId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Получить страницу ресурсов пользователя.
    /// </summary>
    /// <param name="userId">Идентификатор владельца.</param>
    /// <param name="page">Номер страницы, начиная с 1.</param>
    /// <param name="pageSize">Размер страницы.</param>
    /// <param name="cancellationToken">Токен отмены операции.</param>
    /// <returns>Страница ресурсов пользователя.</returns>
    Task<PagedResult<TrackedResource>> GetPageAsync(Guid userId, int page, int pageSize, CancellationToken cancellationToken = default);
}
