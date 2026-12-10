using Microsoft.EntityFrameworkCore;
using WebObserver.CoreApi.Core.Abstractions.Repositories;
using WebObserver.CoreApi.Core.Entities;

namespace WebObserver.CoreApi.Infrastructure.Data.Repositories;

/// <summary>
/// Репозиторий записи отслеживаемых ресурсов на базе <see cref="WriteDbContext" />.
/// </summary>
public class TrackedResourceWriteRepository(WriteDbContext dbContext) : ITrackedResourceWriteRepository
{
    /// <inheritdoc />
    public async Task<TrackedResource?> GetOwnedAsync(Guid id, Guid userId, CancellationToken cancellationToken = default) =>
        await dbContext.TrackedResources
            .FirstOrDefaultAsync(r => r.Id == id && r.UserId == userId && !r.IsDeleted, cancellationToken);

    /// <inheritdoc />
    public async Task AddAsync(TrackedResource resource, CancellationToken cancellationToken = default) =>
        await dbContext.TrackedResources.AddAsync(resource, cancellationToken);

    /// <inheritdoc />
    public async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default) =>
        await dbContext.SaveChangesAsync(cancellationToken);
}
