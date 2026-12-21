using Microsoft.Extensions.Logging;
using WebObserver.CoreApi.Core.Abstractions;
using WebObserver.CoreApi.Core.Entities;

namespace WebObserver.CoreApi.Feature.Observations.GetSnapshot;

/// <summary>
/// Маппинг сущностей снапшота в DTO ответов.
/// </summary>
public static class SnapshotMapper
{
    public static readonly TimeSpan UrlExpiry = TimeSpan.FromMinutes(10);

    /// <summary>
    /// Преобразовать сущность в полиморфный DTO ответа.
    /// </summary>
    /// <param name="snapshot">Сущность снапшота.</param>
    /// <param name="storage">Хранилище S3.</param>
    /// <param name="logger">Логгер.</param>
    /// <returns>Полиморфный DTO ответа.</returns>
    public static async Task<GetSnapshotResponse> ToResponse(this ISnapshot snapshot, IS3Storage storage, ILogger logger)

    {
        switch (snapshot)
        {
            case FileSnapshot fileSnapshot:
                string? presignedUrl = null;
                if (fileSnapshot.ObjectKey is not null)
                {
                    try
                    {
                        presignedUrl = await storage.GetPresignedUrlAsync(fileSnapshot.ObjectKey, UrlExpiry);
                    }
                    catch (Exception ex)
                    {
                        logger.LogWarning(ex, "Произошла ошибка при генерации ссылки для {ObjectKey}",  fileSnapshot.ObjectKey);
                    }
                }

                return new FileGetSnapshotResponse
                {
                    ObservationId = fileSnapshot.ObservationId,
                    OccuredAt = fileSnapshot.Observation!.OccuredAt,
                    Etag = fileSnapshot.Etag,
                    Sha256Sum = fileSnapshot.Sha256Sum,
                    Length = fileSnapshot.Length,
                    PresignedUrl = presignedUrl ?? string.Empty,
                };
            case PlaylistSnapshot playlistSnapshot:
                return new PlaylistGetSnapshotResponse
                {
                    ObservationId = playlistSnapshot.ObservationId,
                    OccuredAt = playlistSnapshot.Observation!.OccuredAt,
                    Videos = playlistSnapshot.Videos
                        .OrderBy(v => v.Position)
                        .Select(v => v.VideoState
                            ?? throw new InvalidOperationException("Состояние ролика снапшота не загружено."))
                        .ToList(),
                };
            case HtmlElementSnapshot elementSnapshot:
                return new HtmlElementGetSnapshotResponse
                {
                    ObservationId = elementSnapshot.ObservationId,
                    OccuredAt = elementSnapshot.Observation!.OccuredAt,
                    Found = elementSnapshot.OuterHtml is not null,
                    InnerHtml = elementSnapshot.InnerHtml,
                    OuterHtml = elementSnapshot.OuterHtml,
                    TextContent = elementSnapshot.TextContent,
                };
            default:
                throw new NotSupportedException($"Тип снапшота '{snapshot.GetType().Name}' не поддерживается.");
        }
    }
}
