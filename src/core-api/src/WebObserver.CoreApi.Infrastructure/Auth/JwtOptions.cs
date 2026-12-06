using System.ComponentModel.DataAnnotations;

namespace WebObserver.CoreApi.Infrastructure.Auth;

/// <summary>
/// Настройки выпуска JWT-токенов.
/// </summary>
public class JwtOptions
{
    /// <summary>
    /// Имя секции конфигурации.
    /// </summary>
    public const string SectionName = "JwtOptions";

    /// <summary>
    /// Издатель токена.
    /// </summary>
    [Required]
    public required string Issuer { get; init; }

    /// <summary>
    /// Аудитория токена.
    /// </summary>
    [Required]
    public required string Audience { get; init; }

    /// <summary>
    /// Секретный ключ подписи токена.
    /// </summary>
    [Required]
    [MinLength(32)]
    public required string SecretKey { get; init; }

    /// <summary>
    /// Время жизни access-токена в минутах.
    /// </summary>
    [Range(1, int.MaxValue)]
    public int LifetimeMinutes { get; init; } = 60;
}
