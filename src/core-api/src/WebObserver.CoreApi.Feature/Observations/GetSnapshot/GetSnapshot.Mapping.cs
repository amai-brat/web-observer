using WebObserver.CoreApi.Core.Abstractions;
using WebObserver.CoreApi.Core.Entities;

namespace WebObserver.CoreApi.Feature.Observations.GetSnapshot;

/// <summary>
/// Маппинг сущностей снапшота в DTO ответов.
/// </summary>
public static class SnapshotMapper
{
    /// <summary>
    /// Преобразовать сущность в полиморфный DTO ответа.
    /// </summary>
    /// <param name="snapshot">Сущность снапшота.</param>
    /// <returns>Полиморфный DTO ответа.</returns>
    public static GetSnapshotResponse ToResponse(this ISnapshot snapshot)
        => snapshot switch
        {
            FileSnapshot fileSnapshot => new FileGetSnapshotResponse
            {
                ObservationId = fileSnapshot.ObservationId,
                OccuredAt = fileSnapshot.Observation!.OccuredAt,
                Etag = fileSnapshot.Etag,
                Sha256Sum = fileSnapshot.Sha256Sum,
                Length = fileSnapshot.Length,
                ContentBase64 = "stub" //Convert.ToBase64String(buffer.ToArray()),
            },
            _ => throw new NotSupportedException($"Тип снапшота '{snapshot.GetType().Name}' не поддерживается.")
        };
}
