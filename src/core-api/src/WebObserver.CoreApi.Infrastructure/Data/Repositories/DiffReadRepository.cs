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
    public async Task<Diff?> GetByObservationAsync(Guid observationId, CancellationToken cancellationToken = default) =>
        await dbContext.Diffs
            .AsNoTracking()
            .FirstOrDefaultAsync(d => d.SecondObservationId == observationId, cancellationToken);
}
