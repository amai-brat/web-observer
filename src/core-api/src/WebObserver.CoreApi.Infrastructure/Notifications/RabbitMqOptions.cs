using System.ComponentModel.DataAnnotations;

namespace WebObserver.CoreApi.Infrastructure.Notifications;

/// <summary>
/// Настройки очереди RabbitMQ для уведомлений.
/// </summary>
public class RabbitMqOptions
{
    /// <summary>
    /// Имя секции конфигурации.
    /// </summary>
    public const string SectionName = "RabbitMqOptions";

    /// <summary>
    /// Включена ли обработка уведомлений.
    /// </summary>
    public bool Enabled { get; init; } = true;

    /// <summary>
    /// Хост RabbitMQ.
    /// </summary>
    [Required]
    public string HostName { get; init; } = "localhost";

    /// <summary>
    /// Порт AMQP.
    /// </summary>
    [Range(1, 65535)]
    public int Port { get; init; } = 5672;

    /// <summary>
    /// Имя пользователя RabbitMQ.
    /// </summary>
    [Required]
    public string UserName { get; init; } = "guest";

    /// <summary>
    /// Пароль пользователя RabbitMQ.
    /// </summary>
    [Required]
    public string Password { get; init; } = "guest";

    /// <summary>
    /// Виртуальный хост RabbitMQ.
    /// </summary>
    [Required]
    public string VirtualHost { get; init; } = "/";

    /// <summary>
    /// Имя exchange для уведомлений.
    /// </summary>
    [Required]
    public string Exchange { get; init; } = "web-observer.notifications";

    /// <summary>
    /// Имя очереди уведомлений.
    /// </summary>
    [Required]
    public string Queue { get; init; } = "web-observer.notifications.email";

    /// <summary>
    /// Ключ маршрутизации уведомлений.
    /// </summary>
    [Required]
    public string RoutingKey { get; init; } = "email";

    /// <summary>
    /// Сколько сообщений обрабатывать одновременно.
    /// </summary>
    [Range(1, 1000)]
    public ushort PrefetchCount { get; init; } = 10;

    /// <summary>
    /// Задержка перед повторной попыткой отправки письма в секундах.
    /// </summary>
    [Range(1, 3600)]
    public int RetryDelaySeconds { get; init; } = 5;

    /// <summary>
    /// Максимальное количество повторных попыток отправки письма.
    /// </summary>
    [Range(0, 100)]
    public int MaxRetries { get; init; } = 5;

    /// <summary>
    /// Задержка перед переподключением к RabbitMQ в секундах.
    /// </summary>
    [Range(1, 3600)]
    public int ReconnectDelaySeconds { get; init; } = 5;
}
