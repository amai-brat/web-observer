using System.ComponentModel.DataAnnotations;

namespace WebObserver.CoreApi.Infrastructure.S3;

/// <summary>
/// Настройки подключения к S3-совместимому хранилищу.
/// </summary>
public class S3Options
{
    /// <summary>
    /// Имя секции конфигурации.
    /// </summary>
    public const string SectionName = "S3Options";

    /// <summary>
    /// URL S3-сервиса, используемый для внутренних запросов к хранилищу.
    /// </summary>
    [Required]
    [Url]
    public required string ServiceUrl { get; init; }

    /// <summary>
    /// Публичный URL S3-сервиса, который попадает в presigned URL.
    /// Если не задан, используется <see cref="ServiceUrl"/>.
    /// </summary>
    [Url]
    public string? PublicServiceUrl { get; init; }

    /// <summary>
    /// Ключ доступа.
    /// </summary>
    [Required]
    public required string AccessKey { get; init; }

    /// <summary>
    /// Секретный ключ.
    /// </summary>
    [Required]
    public required string SecretKey { get; init; }

    /// <summary>
    /// Имя бакета.
    /// </summary>
    [Required]
    public required string Bucket { get; init; }

    /// <summary>
    /// Использовать path-style адресацию вместо virtual-hosted-style.
    /// </summary>
    public bool ForcePathStyle { get; init; } = true;
}
