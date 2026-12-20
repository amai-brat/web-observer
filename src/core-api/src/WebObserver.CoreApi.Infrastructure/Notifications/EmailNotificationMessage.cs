namespace WebObserver.CoreApi.Infrastructure.Notifications;

/// <summary>
/// Уведомление о срабатывании триггера шаблона, полученное из RabbitMQ.
/// </summary>
public sealed class EmailNotificationMessage
{
    /// <summary>
    /// Идентификатор события уведомления.
    /// </summary>
    public Guid EventId { get; init; }

    /// <summary>
    /// Момент наблюдения, в котором сработал триггер.
    /// </summary>
    public DateTimeOffset OccurredAt { get; init; }

    /// <summary>
    /// Идентификатор отслеживаемого ресурса.
    /// </summary>
    public Guid TrackedResourceId { get; init; }

    /// <summary>
    /// Идентификатор владельца ресурса.
    /// </summary>
    public Guid UserId { get; init; }

    /// <summary>
    /// Идентификатор шаблона.
    /// </summary>
    public int TemplateId { get; init; }

    /// <summary>
    /// Название шаблона.
    /// </summary>
    public string TemplateName { get; init; } = string.Empty;

    /// <summary>
    /// Код сработавшего триггера.
    /// </summary>
    public string Trigger { get; init; } = string.Empty;

    /// <summary>
    /// Описание сработавшего триггера.
    /// </summary>
    public string TriggerDescription { get; init; } = string.Empty;

    /// <summary>
    /// URL отслеживаемого ресурса.
    /// </summary>
    public string ResourceUrl { get; init; } = string.Empty;

    /// <summary>
    /// Email получателя.
    /// </summary>
    public string RecipientEmail { get; init; } = string.Empty;

    /// <summary>
    /// Идентификатор наблюдения, вызвавшего триггер.
    /// </summary>
    public Guid ObservationId { get; init; }

    /// <summary>
    /// Краткое описание изменения.
    /// </summary>
    public string Summary { get; init; } = string.Empty;

    /// <summary>
    /// Подробности изменения.
    /// </summary>
    public IReadOnlyList<NotificationDetail>? Details { get; init; }
}

/// <summary>
/// Подпись и значение подробности уведомления.
/// </summary>
public sealed class NotificationDetail
{
    /// <summary>
    /// Подпись подробности.
    /// </summary>
    public string Label { get; init; } = string.Empty;

    /// <summary>
    /// Значение подробности.
    /// </summary>
    public string Value { get; init; } = string.Empty;
}
