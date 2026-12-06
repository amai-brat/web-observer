namespace WebObserver.CoreApi.Core.Abstractions;

/// <summary>
/// Генерация JWT access-токенов.
/// </summary>
public interface IJwtTokenGenerator
{
    /// <summary>
    /// Создаёт access-токен для указанного пользователя.
    /// </summary>
    public string GenerateToken(Guid userId, string name, string email);
}
