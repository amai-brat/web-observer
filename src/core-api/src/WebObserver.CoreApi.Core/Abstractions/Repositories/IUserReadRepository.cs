using WebObserver.CoreApi.Core.Entities;

namespace WebObserver.CoreApi.Core.Abstractions.Repositories;

/// <summary>
/// Репозиторий чтения пользователей.
/// </summary>
public interface IUserReadRepository
{
    /// <summary>
    /// Найти пользователя по email.
    /// </summary>
    /// <param name="email">Email пользователя.</param>
    /// <param name="cancellationToken">Токен отмены операции.</param>
    /// <returns>Найденный пользователь или null.</returns>
    Task<User?> GetByEmailAsync(string email, CancellationToken cancellationToken = default);
}
