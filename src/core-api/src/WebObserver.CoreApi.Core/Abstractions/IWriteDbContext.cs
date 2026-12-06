using Microsoft.EntityFrameworkCore;
using WebObserver.CoreApi.Core.Entities;

namespace WebObserver.CoreApi.Core.Abstractions;

/// <summary>
/// Контекст записи, используемый для изменения данных.
/// </summary>
public interface IWriteDbContext
{
    /// <summary>
    /// Набор пользователей.
    /// </summary>
    public DbSet<User> Users { get; }

    /// <summary>
    /// Набор шаблонов.
    /// </summary>
    public DbSet<Template> Templates { get; }

    /// <summary>
    /// Набор отслеживаемых ресурсов.
    /// </summary>
    public DbSet<TrackedResource> TrackedResources { get; }

    /// <summary>
    /// Набор наблюдений.
    /// </summary>
    public DbSet<Observation> Observations { get; }

    /// <summary>
    /// Набор диффов.
    /// </summary>
    public DbSet<Diff> Diffs { get; }

    /// <summary>
    /// Набор снапшотов файлов.
    /// </summary>
    public DbSet<FileSnapshot> FileSnapshots { get; }

    /// <summary>
    /// Сохраняет накопленные изменения в БД.
    /// </summary>
    /// <param name="cancellationToken">Токен отмены операции.</param>
    /// <returns>Количество изменённых записей.</returns>
    public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
