using WebObserver.CoreApi.Core.Entities;

namespace WebObserver.CoreApi.Feature.TrackedResources.Get;

/// <summary>
/// Маппинг сущностей отслеживаемых ресурсов в DTO ответов.
/// </summary>
public static class TrackedResourceMapper
{
    /// <summary>
    /// Преобразовать сущность в полиморфный DTO ответа.
    /// </summary>
    /// <param name="resource">Сущность отслеживаемого ресурса.</param>
    /// <returns>Полиморфный DTO ответа.</returns>
    public static GetTrackedResourceResponse ToResponse(this TrackedResource resource) =>
        resource switch
        {
            FileTrackedResource file => new FileGetTrackedResourceResponse
            {
                Id = file.Id,
                TemplateId = file.TemplateId,
                CronExpression = file.CronExpression,
                StartedAt = file.StartedAt,
                EndedAt = file.EndedAt,
                LastChangeAt = file.LastChangeAt,
                LastObservationAt = file.LastObservationAt,
                NextRunAt = file.NextRunAt,
                SaveToStorage = file.SaveToStorage,
                FileUrl = file.FileUrl,
            },
            _ => throw new NotSupportedException($"Тип ресурса '{resource.GetType().Name}' не поддерживается."),
        };
}
