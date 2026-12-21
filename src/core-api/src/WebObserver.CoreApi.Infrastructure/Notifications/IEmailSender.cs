namespace WebObserver.CoreApi.Infrastructure.Notifications;

/// <summary>
/// Отправляет email-уведомление о срабатывании триггера.
/// </summary>
public interface IEmailSender
{
    /// <summary>
    /// Отправить письмо получателю из сообщения.
    /// </summary>
    Task SendAsync(EmailNotificationMessage message, CancellationToken cancellationToken = default);
}
