using WebObserver.CoreApi.Core.Entities;

namespace WebObserver.CoreApi.Core.Abstractions.Repositories;

/// <summary>
/// Репозиторий записи отслеживаемых ресурсов.
/// </summary>
public interface ITrackedResourceWriteRepository
{
    /// <summary>
    /// Получить отслеживаемый ресурс пользователя по идентификатору для изменения.
    /// </summary>
    /// <param name="id">Идентификатор ресурса.</param>
    /// <param name="userId">Идентификатор владельца.</param>
    /// <param name="cancellationToken">Токен отмены операции.</param>
    /// <returns>Найденный ресурс или null.</returns>
    Task<TrackedResource?> GetOwnedAsync(Guid id, Guid userId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Добавить новый отслеживаемый ресурс.
    /// </summary>
    /// <param name="resource">Добавляемый ресурс.</param>
    /// <param name="cancellationToken">Токен отмены операции.</param>
    /// <returns>Задача, представляющая операцию добавления.</returns>
    Task AddAsync(TrackedResource resource, CancellationToken cancellationToken = default);

    /// <summary>
    /// Сохранить накопленные изменения.
    /// </summary>
    /// <param name="cancellationToken">Токен отмены операции.</param>
    /// <returns>Количество изменённых записей.</returns>
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
