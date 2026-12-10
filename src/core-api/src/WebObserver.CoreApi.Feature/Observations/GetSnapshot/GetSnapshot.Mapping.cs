using WebObserver.CoreApi.Core.Abstractions;
using WebObserver.CoreApi.Core.Entities;

namespace WebObserver.CoreApi.Feature.Observations.GetSnapshot;

/// <summary>
/// Маппинг сущностей снапшота в DTO ответов.
/// </summary>
public static class SnapshotMapper
{
    //public static readonly TimeSpan UrlExpiry = TimeSpan.FromMinutes(10); 
    
    /// <summary>
    /// Преобразовать сущность в полиморфный DTO ответа.
    /// </summary>
    /// <param name="snapshot">Сущность снапшота.</param>
    /// <param name="storage">Хранилище S3.</param>
    /// <returns>Полиморфный DTO ответа.</returns>
    public static GetSnapshotResponse ToResponse(this ISnapshot snapshot, IS3Storage storage)
        => snapshot switch
        {
            FileSnapshot fileSnapshot => new FileGetSnapshotResponse
            {
                ObservationId = fileSnapshot.ObservationId,
                OccuredAt = fileSnapshot.Observation!.OccuredAt,
                Etag = fileSnapshot.Etag,
                Sha256Sum = fileSnapshot.Sha256Sum,
                Length = fileSnapshot.Length,
                PresignedUrl = fileSnapshot.ObjectKey is null
                    ? string.Empty
                    : "stub" // await storage.GetPresignedUrlAsync(fileSnapshot.ObjectKey, UrlExpiry, default)
            },
            _ => throw new NotSupportedException($"Тип снапшота '{snapshot.GetType().Name}' не поддерживается.")
        };
}
