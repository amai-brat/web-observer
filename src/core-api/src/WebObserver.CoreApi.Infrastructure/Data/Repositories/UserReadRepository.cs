using Microsoft.EntityFrameworkCore;
using WebObserver.CoreApi.Core.Abstractions.Repositories;
using WebObserver.CoreApi.Core.Entities;

namespace WebObserver.CoreApi.Infrastructure.Data.Repositories;

/// <summary>
/// Репозиторий чтения пользователей на базе <see cref="ReadDbContext" />.
/// </summary>
public class UserReadRepository(ReadDbContext dbContext) : IUserReadRepository
{
    /// <inheritdoc />
    public async Task<User?> GetByEmailAsync(string email, CancellationToken cancellationToken = default) =>
        await dbContext.Users
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.Email == email, cancellationToken);
}
