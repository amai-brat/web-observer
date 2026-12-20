using MailKit;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Options;
using MimeKit;

namespace WebObserver.CoreApi.Infrastructure.Notifications;

/// <summary>
/// Отправляет уведомления через SMTP (локально — Mailpit).
/// </summary>
public sealed class SmtpEmailSender(IOptions<SmtpOptions> options) : IEmailSender
{
    private readonly SmtpOptions _options = options.Value;

    /// <inheritdoc />
    public async Task SendAsync(EmailNotificationMessage message, CancellationToken cancellationToken = default)
    {
        if (!MailboxAddress.TryParse(message.RecipientEmail, out var recipient))
        {
            throw new InvalidOperationException($"Некорректный email получателя: '{message.RecipientEmail}'.");
        }

        var email = new MimeMessage();
        email.From.Add(new MailboxAddress(_options.FromName, _options.FromAddress));
        email.To.Add(recipient);
        email.Subject = EmailNotificationFormatter.BuildSubject(message);
        email.Body = new TextPart("plain")
        {
            Text = EmailNotificationFormatter.BuildBody(message),
        };

        var security = _options.UseSsl
            ? SecureSocketOptions.SslOnConnect
            : _options.UseStartTls
                ? SecureSocketOptions.StartTls
                : SecureSocketOptions.None;

        await using var client = new SmtpClient();
        await client.ConnectAsync(_options.Host, _options.Port, security, cancellationToken);
        if (!string.IsNullOrWhiteSpace(_options.UserName))
        {
            await client.AuthenticateAsync(_options.UserName, _options.Password ?? string.Empty, cancellationToken);
        }
        await client.SendAsync(email, cancellationToken);
        await client.DisconnectAsync(true, cancellationToken);
    }
}
