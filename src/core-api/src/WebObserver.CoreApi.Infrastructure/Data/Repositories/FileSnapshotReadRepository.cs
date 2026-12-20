using Microsoft.EntityFrameworkCore;
using WebObserver.CoreApi.Core.Abstractions;
using WebObserver.CoreApi.Core.Abstractions.Repositories;

namespace WebObserver.CoreApi.Infrastructure.Data.Repositories;

/// <summary>
/// Репозиторий чтения снимков файлов на базе <see cref="ReadDbContext" />.
/// </summary>
public class SnapshotReadRepository(ReadDbContext dbContext) : ISnapshotReadRepository
{
    /// <inheritdoc />
    public async Task<ISnapshot?> GetForObservationAsync(Guid observationId, Guid trackedResourceId, CancellationToken cancellationToken = default)
    {
        var resourceType = await dbContext.TrackedResources
            .AsNoTracking()
            .Where(r => r.Id == trackedResourceId)
            .Select(r => r.Template != null ? r.Template.Discriminator : null)
            .FirstOrDefaultAsync(cancellationToken);

        switch (resourceType)
        {
            case "file":
                return await dbContext.FileSnapshots
                    .AsNoTracking()
                    .Where(s => s.ObservationId == observationId && s.Observation!.TrackedResourceId == trackedResourceId)
                    .Include(s => s.Observation)
                    .FirstOrDefaultAsync(cancellationToken);

            case "youtube_playlist":
                return await dbContext.PlaylistSnapshots
                    .AsNoTracking()
                    .Where(s => s.ObservationId == observationId && s.Observation!.TrackedResourceId == trackedResourceId)
                    .Include(s => s.Observation)
                    .Include(s => s.Videos)
                    .ThenInclude(v => v.VideoState)
                    .FirstOrDefaultAsync(cancellationToken);

            case "html_element":
                return await dbContext.HtmlElementSnapshots
                    .AsNoTracking()
                    .Where(s => s.ObservationId == observationId && s.Observation!.TrackedResourceId == trackedResourceId)
                    .Include(s => s.Observation)
                    .FirstOrDefaultAsync(cancellationToken);

            default:
                throw new NotSupportedException($"Тип ресурса '{resourceType}' не поддерживается.");
        }
    }
}
