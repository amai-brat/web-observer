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
            YoutubePlaylistTrackedResource playlist => new YoutubePlaylistGetTrackedResourceResponse
            {
                Id = playlist.Id,
                TemplateId = playlist.TemplateId,
                CronExpression = playlist.CronExpression,
                StartedAt = playlist.StartedAt,
                EndedAt = playlist.EndedAt,
                LastChangeAt = playlist.LastChangeAt,
                LastObservationAt = playlist.LastObservationAt,
                NextRunAt = playlist.NextRunAt,
                SaveToStorage = playlist.SaveToStorage,
                PlaylistUrl = playlist.PlaylistUrl,
                PlaylistName = playlist.PlaylistName,
                UnavailableVideos = playlist.UnavailableVideos
                    .OrderBy(v => v.VideoId, StringComparer.Ordinal)
                    .Select(v => new PlaylistUnavailableVideoResponse
                    {
                        VideoId = v.VideoId,
                        SavedVideoState = v.SavedVideoState,
                        CurrentVideoState = v.CurrentVideoState
                            ?? throw new InvalidOperationException("Текущее состояние недоступного ролика не загружено."),
                    })
                    .ToList(),
            },
            HtmlElementTrackedResource element => new HtmlElementGetTrackedResourceResponse
            {
                Id = element.Id,
                TemplateId = element.TemplateId,
                CronExpression = element.CronExpression,
                StartedAt = element.StartedAt,
                EndedAt = element.EndedAt,
                LastChangeAt = element.LastChangeAt,
                LastObservationAt = element.LastObservationAt,
                NextRunAt = element.NextRunAt,
                SaveToStorage = element.SaveToStorage,
                PageUrl = element.PageUrl,
                XPath = element.XPath,
            },
            _ => throw new NotSupportedException($"Тип ресурса '{resource.GetType().Name}' не поддерживается."),
        };
}
