using System.ComponentModel.DataAnnotations;

namespace WebObserver.CoreApi.Infrastructure.Notifications;

/// <summary>
/// Настройки SMTP-отправки уведомлений.
/// </summary>
public class SmtpOptions
{
    /// <summary>
    /// Имя секции конфигурации.
    /// </summary>
    public const string SectionName = "SmtpOptions";

    /// <summary>
    /// Хост SMTP-сервера.
    /// </summary>
    [Required]
    public string Host { get; init; } = "localhost";

    /// <summary>
    /// Порт SMTP-сервера.
    /// </summary>
    [Range(1, 65535)]
    public int Port { get; init; } = 1025;

    /// <summary>
    /// Использовать TLS сразу после подключения (SMTPS).
    /// </summary>
    public bool UseSsl { get; init; }

    /// <summary>
    /// Использовать STARTTLS после подключения.
    /// </summary>
    public bool UseStartTls { get; init; }

    /// <summary>
    /// Email отправителя.
    /// </summary>
    [Required]
    [EmailAddress]
    public string FromAddress { get; init; } = "noreply@web-observer.local";

    /// <summary>
    /// Имя отправителя.
    /// </summary>
    [Required]
    public string FromName { get; init; } = "WebObserver";

    /// <summary>
    /// Имя пользователя SMTP для аутентификации. Необязательно для Mailpit.
    /// </summary>
    public string? UserName { get; init; }

    /// <summary>
    /// Пароль SMTP для аутентификации.
    /// </summary>
    public string? Password { get; init; }
}
