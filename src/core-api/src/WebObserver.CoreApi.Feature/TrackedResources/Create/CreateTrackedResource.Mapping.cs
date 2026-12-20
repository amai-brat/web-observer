using WebObserver.CoreApi.Core.Abstractions;
using WebObserver.CoreApi.Core.Entities;
using WebObserver.CoreApi.Feature.Scheduling;

namespace WebObserver.CoreApi.Feature.TrackedResources.Create;

/// <summary>
/// Маппинг запроса создания отслеживаемых ресурсов в сущности.
/// </summary>
public static class TrackedResourceMapper
{
    /// <summary>
    /// Преобразовать запрос создания отслеживаемых ресурсов в сущность.
    /// </summary>
    /// <param name="request">Запрос создания отслеживаемого ресурса.</param>
    /// <param name="currentUser">Пользователь.</param>
    /// <param name="template">Шаблон.</param>
    /// <returns>Отслеживаемый ресурс.</returns>
    public static TrackedResource ToTrackedResource(this CreateTrackedResourceRequest request, ICurrentUser currentUser, Template template) =>
        request switch
        {
            CreateFileTrackedResourceRequest file => new FileTrackedResource
            {
                UserId = currentUser.Id,
                TemplateId = template.Id,
                CronExpression = file.CronExpression,
                NextRunAt = CronSchedule.GetNextOccurrence(file.CronExpression, DateTimeOffset.UtcNow),
                SaveToStorage = file.SaveToStorage,
                FileUrl = file.FileUrl,
            },
            CreateYoutubePlaylistTrackedResourceRequest playlist => new YoutubePlaylistTrackedResource
            {
                UserId = currentUser.Id,
                TemplateId = template.Id,
                CronExpression = playlist.CronExpression,
                NextRunAt = CronSchedule.GetNextOccurrence(playlist.CronExpression, DateTimeOffset.UtcNow),
                SaveToStorage = null,
                PlaylistUrl = playlist.PlaylistUrl,
            },
            CreateHtmlElementTrackedResourceRequest element => new HtmlElementTrackedResource
            {
                UserId = currentUser.Id,
                TemplateId = template.Id,
                CronExpression = element.CronExpression,
                // Первое наблюдение выполняется сразу, чтобы ошибка в XPath обнаружилась до срока по расписанию.
                NextRunAt = DateTimeOffset.UtcNow,
                SaveToStorage = null,
                PageUrl = element.PageUrl,
                XPath = element.XPath,
            },
            _ => throw new NotSupportedException($"Тип запроса '{request.GetType().Name}' не поддерживается."),
        };
}
