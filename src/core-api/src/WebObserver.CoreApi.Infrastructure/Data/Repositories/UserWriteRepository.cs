using Microsoft.EntityFrameworkCore;
using WebObserver.CoreApi.Core.Abstractions.Repositories;
using WebObserver.CoreApi.Core.Entities;

namespace WebObserver.CoreApi.Infrastructure.Data.Repositories;

/// <summary>
/// Репозиторий записи пользователей на базе <see cref="WriteDbContext" />.
/// </summary>
public class UserWriteRepository(WriteDbContext dbContext) : IUserWriteRepository
{
    /// <inheritdoc />
    public async Task<bool> ExistsByEmailAsync(string email, CancellationToken cancellationToken = default) =>
        await dbContext.Users.AnyAsync(u => u.Email == email, cancellationToken);

    /// <inheritdoc />
    public async Task AddAsync(User user, CancellationToken cancellationToken = default) =>
        await dbContext.Users.AddAsync(user, cancellationToken);

    /// <inheritdoc />
    public async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default) =>
        await dbContext.SaveChangesAsync(cancellationToken);
}
