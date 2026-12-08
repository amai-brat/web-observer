using Microsoft.EntityFrameworkCore;
using WebObserver.CoreApi.Core.Abstractions.Repositories;
using WebObserver.CoreApi.Core.Entities;

namespace WebObserver.CoreApi.Infrastructure.Data.Repositories;

/// <summary>
/// Репозиторий чтения наблюдений на базе <see cref="ReadDbContext" />.
/// </summary>
public class ObservationReadRepository(ReadDbContext dbContext) : IObservationReadRepository
{
    /// <inheritdoc />
    public async Task<bool> ExistsForTrackedResourceAsync(Guid id, Guid trackedResourceId, CancellationToken cancellationToken = default) => 
        await dbContext.Observations
            .AsNoTracking()
            .AnyAsync(o => o.Id == id && o.TrackedResourceId == trackedResourceId, cancellationToken);

    /// <inheritdoc />
    public async Task<PagedResult<Observation>> GetPageForTrackedResourceAsync(Guid trackedResourceId, int page, int pageSize, CancellationToken cancellationToken = default)
    {
        var query = dbContext.Observations
            .AsNoTracking()
            .Where(o => o.TrackedResourceId == trackedResourceId);

        var totalCount = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderByDescending(o => o.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<Observation> { Items = items, TotalCount = totalCount };
    }
}
