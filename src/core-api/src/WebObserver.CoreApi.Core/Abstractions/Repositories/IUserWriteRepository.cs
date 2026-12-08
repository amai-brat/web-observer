using WebObserver.CoreApi.Core.Entities;

namespace WebObserver.CoreApi.Core.Abstractions.Repositories;

/// <summary>
/// Репозиторий записи пользователей.
/// </summary>
public interface IUserWriteRepository
{
    /// <summary>
    /// Проверить существование пользователя с указанным email.
    /// </summary>
    /// <param name="email">Email пользователя.</param>
    /// <param name="cancellationToken">Токен отмены операции.</param>
    /// <returns>True, если пользователь с таким email существует.</returns>
    Task<bool> ExistsByEmailAsync(string email, CancellationToken cancellationToken = default);

    /// <summary>
    /// Добавить нового пользователя.
    /// </summary>
    /// <param name="user">Добавляемый пользователь.</param>
    /// <param name="cancellationToken">Токен отмены операции.</param>
    /// <returns>Задача, представляющая операцию добавления.</returns>
    Task AddAsync(User user, CancellationToken cancellationToken = default);

    /// <summary>
    /// Сохранить накопленные изменения.
    /// </summary>
    /// <param name="cancellationToken">Токен отмены операции.</param>
    /// <returns>Количество изменённых записей.</returns>
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
