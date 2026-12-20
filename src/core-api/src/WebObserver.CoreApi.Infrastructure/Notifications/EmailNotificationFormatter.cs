using System.Text;

namespace WebObserver.CoreApi.Infrastructure.Notifications;

/// <summary>
/// Формирует тему и текст письма о срабатывании триггера.
/// </summary>
public static class EmailNotificationFormatter
{
    /// <summary>
    /// Сформировать тему письма.
    /// </summary>
    public static string BuildSubject(EmailNotificationMessage message)
    {
        var template = CleanSubjectPart(message.TemplateName);
        var trigger = CleanSubjectPart(string.IsNullOrWhiteSpace(message.TriggerDescription)
            ? message.Trigger
            : message.TriggerDescription);

        var subject = "[WebObserver]";
        if (template.Length > 0)
        {
            subject += $" {template}";
        }
        if (trigger.Length > 0)
        {
            subject += $": {trigger}";
        }
        return subject;
    }

    /// <summary>
    /// Сформировать текст письма.
    /// </summary>
    public static string BuildBody(EmailNotificationMessage message)
    {
        var builder = new StringBuilder();
        builder.AppendLine("Здравствуйте!");
        builder.AppendLine();
        builder.AppendLine("Сработал триггер отслеживаемого ресурса.");
        builder.AppendLine();

        var template = string.IsNullOrWhiteSpace(message.TemplateName)
            ? $"#{message.TemplateId}"
            : message.TemplateName;
        var trigger = string.IsNullOrWhiteSpace(message.TriggerDescription)
            ? message.Trigger
            : message.TriggerDescription;

        AppendField(builder, "Шаблон", template);
        AppendField(builder, "Триггер", trigger);
        if (!string.IsNullOrWhiteSpace(message.Summary))
        {
            AppendField(builder, "Изменение", message.Summary);
        }
        if (!string.IsNullOrWhiteSpace(message.ResourceUrl))
        {
            AppendField(builder, "Ресурс", message.ResourceUrl);
        }
        AppendField(builder, "Наблюдение", message.ObservationId.ToString());
        AppendField(builder, "Время", message.OccurredAt.ToString("yyyy-MM-dd HH:mm:ss 'UTC'"));

        if (message.Details is { Count: > 0 })
        {
            builder.AppendLine();
            builder.AppendLine("Подробности:");
            foreach (var detail in message.Details)
            {
                var label = string.IsNullOrWhiteSpace(detail.Label) ? "—" : detail.Label.Trim();
                var value = string.IsNullOrWhiteSpace(detail.Value) ? "—" : detail.Value.Trim();
                builder.AppendLine($"- {label}: {value}");
            }
        }

        return builder.ToString();
    }

    private static void AppendField(StringBuilder builder, string label, string value)
    {
        builder.AppendLine($"{label}: {value}");
    }

    private static string CleanSubjectPart(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return string.Empty;
        }
        return string.Join(' ', value.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
    }
}
