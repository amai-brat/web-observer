using System.ComponentModel.DataAnnotations;

namespace WebObserver.CoreApi.Infrastructure.S3;

/// <summary>
/// Настройки подключения к S3-совместимому хранилищу.
/// </summary>
public class S3Options
{
    public const string SectionName = "S3Options";

    [Required]
    [Url]
    public required string ServiceUrl { get; init; }

    [Required]
    public required string AccessKey { get; init; }

    [Required]
    public required string SecretKey { get; init; }

    [Required]
    public required string Bucket { get; init; }

    /// <summary>
    /// Использовать path-style адресацию вместо virtual-hosted-style.
    /// </summary>
    public bool ForcePathStyle { get; init; } = true;
}
