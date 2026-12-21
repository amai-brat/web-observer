using System.Text.Json;
using WebObserver.CoreApi.Infrastructure.Notifications;
using Xunit;

namespace WebObserver.CoreApi.Tests.Notifications;

/// <summary>
/// Тесты формирования email-уведомлений.
/// </summary>
public class EmailNotificationFormatterTests
{
    [Fact]
    public void BuildSubject_UsesTemplateAndTrigger()
    {
        var message = new EmailNotificationMessage
        {
            TemplateName = "Файл в интернете",
            Trigger = "file_sha256_changed",
            TriggerDescription = "Изменился SHA-256 файла",
        };

        var subject = EmailNotificationFormatter.BuildSubject(message);

        Assert.Equal("[WebObserver] Файл в интернете: Изменился SHA-256 файла", subject);
    }

    [Fact]
    public void BuildBody_IncludesSummaryDetailsAndResource()
    {
        var message = new EmailNotificationMessage
        {
            EventId = Guid.NewGuid(),
            OccurredAt = new DateTimeOffset(2026, 12, 20, 12, 30, 0, TimeSpan.Zero),
            TrackedResourceId = Guid.NewGuid(),
            TemplateId = 1,
            TemplateName = "Файл в интернете",
            Trigger = "file_sha256_changed",
            TriggerDescription = "Изменился SHA-256 файла",
            ResourceUrl = "https://example.com/file.bin",
            RecipientEmail = "user@example.com",
            ObservationId = Guid.NewGuid(),
            Summary = "Изменился SHA-256 файла",
            Details =
            [
                new NotificationDetail { Label = "SHA-256 было", Value = "old" },
                new NotificationDetail { Label = "SHA-256 стало", Value = "new" },
            ],
        };

        var body = EmailNotificationFormatter.BuildBody(message);

        Assert.Contains("https://example.com/file.bin", body);
        Assert.Contains("Изменился SHA-256 файла", body);
        Assert.Contains("- SHA-256 было: old", body);
        Assert.Contains("- SHA-256 стало: new", body);
    }

    [Fact]
    public void Deserialize_CollectorMessage()
    {
        const string json = """
            {
              "eventId": "019b3f50-6a11-7e8a-9b3a-5d5f9b6c0001",
              "occurredAt": "2026-12-20T12:30:00Z",
              "trackedResourceId": "019b3f50-6a11-7e8a-9b3a-5d5f9b6c0002",
              "userId": "019b3f50-6a11-7e8a-9b3a-5d5f9b6c0003",
              "templateId": 1,
              "templateName": "Файл в интернете",
              "trigger": "file_sha256_changed",
              "triggerDescription": "Изменился SHA-256 файла",
              "resourceUrl": "https://example.com/file.bin",
              "recipientEmail": "user@example.com",
              "observationId": "019b3f50-6a11-7e8a-9b3a-5d5f9b6c0004",
              "summary": "Изменился SHA-256 файла",
              "details": [{ "label": "SHA-256 стало", "value": "new" }]
            }
            """;

        var message = JsonSerializer.Deserialize<EmailNotificationMessage>(
            json,
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

        Assert.NotNull(message);
        Assert.Equal("user@example.com", message!.RecipientEmail);
        Assert.Equal("file_sha256_changed", message.Trigger);
        Assert.Single(message.Details!);
        Assert.Equal("SHA-256 стало", message.Details![0].Label);
    }
}
