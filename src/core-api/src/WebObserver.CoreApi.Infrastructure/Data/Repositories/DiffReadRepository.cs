using Microsoft.EntityFrameworkCore;
using WebObserver.CoreApi.Core.Abstractions.Repositories;
using WebObserver.CoreApi.Core.Entities;

namespace WebObserver.CoreApi.Infrastructure.Data.Repositories;

/// <summary>
/// Репозиторий чтения диффов на базе <see cref="ReadDbContext" />.
/// </summary>
public class DiffReadRepository(ReadDbContext dbContext) : IDiffReadRepository
{
    /// <inheritdoc />
    public async Task<Diff?> GetForObservationAsync(Guid observationId, Guid trackedResourceId, CancellationToken cancellationToken = default) =>
        await dbContext.Diffs
            .AsNoTracking()
            .Where(d => d.SecondObservationId == observationId && 
                        d.SecondObservation!.TrackedResourceId == trackedResourceId)
            .FirstOrDefaultAsync(cancellationToken);
}
