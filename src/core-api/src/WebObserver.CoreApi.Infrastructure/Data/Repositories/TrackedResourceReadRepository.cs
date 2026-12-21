using Microsoft.EntityFrameworkCore;
using WebObserver.CoreApi.Core.Abstractions.Repositories;
using WebObserver.CoreApi.Core.Entities;

namespace WebObserver.CoreApi.Infrastructure.Data.Repositories;

/// <summary>
/// Репозиторий чтения отслеживаемых ресурсов на базе <see cref="ReadDbContext" />.
/// </summary>
public class TrackedResourceReadRepository(ReadDbContext dbContext) : ITrackedResourceReadRepository
{
    /// <inheritdoc />
    public async Task<TrackedResource?> GetOwnedAsync(Guid id, Guid userId, CancellationToken cancellationToken = default) =>
        await dbContext.TrackedResources
            .AsNoTracking()
            .Include(r => r.Template)
            .Include(r => ((YoutubePlaylistTrackedResource)r).UnavailableVideos)
                .ThenInclude(v => v.SavedVideoState)
            .Include(r => ((YoutubePlaylistTrackedResource)r).UnavailableVideos)
                .ThenInclude(v => v.CurrentVideoState)
            .FirstOrDefaultAsync(r => r.Id == id && r.UserId == userId && !r.IsDeleted, cancellationToken);

    /// <inheritdoc />
    public async Task<bool> ExistsOwnedAsync(Guid id, Guid userId, CancellationToken cancellationToken = default) =>
        await dbContext.TrackedResources
            .AsNoTracking()
            .AnyAsync(r => r.Id == id && r.UserId == userId && !r.IsDeleted, cancellationToken);

    /// <inheritdoc />
    public async Task<PagedResult<TrackedResource>> GetPageAsync(Guid userId, int page, int pageSize, CancellationToken cancellationToken = default)
    {
        var query = dbContext.TrackedResources
            .AsNoTracking()
            .Where(r => r.UserId == userId && !r.IsDeleted);

        var totalCount = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderByDescending(r => r.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<TrackedResource> { Items = items, TotalCount = totalCount };
    }
}
