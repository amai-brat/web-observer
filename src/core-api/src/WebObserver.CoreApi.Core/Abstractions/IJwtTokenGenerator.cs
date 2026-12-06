namespace WebObserver.CoreApi.Core.Abstractions;

/// <summary>
/// Генерация JWT access-токенов.
/// </summary>
public interface IJwtTokenGenerator
{
    /// <summary>
    /// Создаёт access-токен для указанного пользователя.
    /// </summary>
    /// <param name="userId">Идентификатор пользователя.</param>
    /// <param name="name">Имя пользователя.</param>
    /// <param name="email">Email пользователя.</param>
    /// <returns>JWT access-токен.</returns>
    public string GenerateToken(Guid userId, string name, string email);
}
