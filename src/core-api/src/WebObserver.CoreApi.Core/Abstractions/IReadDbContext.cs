using Microsoft.EntityFrameworkCore;
using WebObserver.CoreApi.Core.Entities;

namespace WebObserver.CoreApi.Core.Abstractions;

/// <summary>
/// Контекст чтения, используемый для запросов данных.
/// </summary>
public interface IReadDbContext
{
    public DbSet<User> Users { get; }

    public DbSet<Template> Templates { get; }

    public DbSet<TrackedResource> TrackedResources { get; }

    public DbSet<Observation> Observations { get; }

    public DbSet<Diff> Diffs { get; }

    public DbSet<FileSnapshot> FileSnapshots { get; }
}
