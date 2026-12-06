using System.ComponentModel.DataAnnotations;

namespace WebObserver.CoreApi.Infrastructure.Auth;

/// <summary>
/// Настройки выпуска JWT-токенов.
/// </summary>
public class JwtOptions
{
    public const string SectionName = "JwtOptions";

    [Required]
    public required string Issuer { get; init; }

    [Required]
    public required string Audience { get; init; }

    [Required]
    [MinLength(32)]
    public required string SecretKey { get; init; }

    /// <summary>
    /// Время жизни access-токена в минутах.
    /// </summary>
    [Range(1, int.MaxValue)]
    public int LifetimeMinutes { get; init; } = 60;
}
