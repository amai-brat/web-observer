using Microsoft.EntityFrameworkCore;
using WebObserver.CoreApi.Core.Entities;

namespace WebObserver.CoreApi.Core.Abstractions;

/// <summary>
/// Контекст записи, используемый для изменения данных.
/// </summary>
public interface IWriteDbContext
{
    public DbSet<User> Users { get; }

    public DbSet<Template> Templates { get; }

    public DbSet<TrackedResource> TrackedResources { get; }

    public DbSet<Observation> Observations { get; }

    public DbSet<Diff> Diffs { get; }

    public DbSet<FileSnapshot> FileSnapshots { get; }

    /// <summary>
    /// Сохраняет накопленные изменения в БД.
    /// </summary>
    public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
