using Microsoft.EntityFrameworkCore;
using WebObserver.CoreApi.Core.Abstractions.Repositories;

namespace WebObserver.CoreApi.Infrastructure.Data.Repositories;

/// <summary>
/// Репозиторий чтения снимков файлов на базе <see cref="ReadDbContext" />.
/// </summary>
public class FileSnapshotReadRepository(ReadDbContext dbContext) : IFileSnapshotReadRepository
{
    /// <inheritdoc />
    public async Task<SnapshotInfo?> GetForObservationAsync(Guid observationId, Guid trackedResourceId, CancellationToken cancellationToken = default) =>
        await dbContext.FileSnapshots
            .AsNoTracking()
            .Where(s => s.ObservationId == observationId && s.Observation!.TrackedResourceId == trackedResourceId)
            .Select(s => new SnapshotInfo
            {
                ObservationId = s.ObservationId,
                OccuredAt = s.Observation!.OccuredAt,
                Etag = s.Etag,
                Sha256Sum = s.Sha256Sum,
                Length = s.Length,
                ObjectKey = s.ObjectKey,
            })
            .FirstOrDefaultAsync(cancellationToken);
}
