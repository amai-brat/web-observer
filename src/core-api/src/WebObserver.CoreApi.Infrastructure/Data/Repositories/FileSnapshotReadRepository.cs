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

        IQueryable<ISnapshot> source = resourceType switch
        {
            "file" => dbContext.FileSnapshots.AsNoTracking(),
            _ => throw new NotSupportedException($"Тип ресурса '{resourceType}' не поддерживается.")
        };
        
        return await source
            .Where(s => s.ObservationId == observationId && s.Observation!.TrackedResourceId == trackedResourceId)
            .Include(s => s.Observation)
            .FirstOrDefaultAsync(cancellationToken);
    }
}
