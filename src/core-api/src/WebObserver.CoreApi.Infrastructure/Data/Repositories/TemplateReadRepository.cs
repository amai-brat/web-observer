using Microsoft.EntityFrameworkCore;
using WebObserver.CoreApi.Core.Abstractions.Repositories;
using WebObserver.CoreApi.Core.Entities;

namespace WebObserver.CoreApi.Infrastructure.Data.Repositories;

/// <summary>
/// Репозиторий чтения шаблонов на базе <see cref="ReadDbContext" />.
/// </summary>
public class TemplateReadRepository(ReadDbContext dbContext) : ITemplateReadRepository
{
    /// <inheritdoc />
    public async Task<IReadOnlyList<Template>> GetAllAsync(CancellationToken cancellationToken = default) =>
        await dbContext.Templates
            .AsNoTracking()
            .OrderBy(t => t.Id)
            .ToListAsync(cancellationToken);

    /// <inheritdoc />
    public async Task<Template?> GetByIdAsync(int id, CancellationToken cancellationToken = default) =>
        await dbContext.Templates
            .AsNoTracking()
            .FirstOrDefaultAsync(t => t.Id == id, cancellationToken);
}
