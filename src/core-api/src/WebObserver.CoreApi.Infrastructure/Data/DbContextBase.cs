using Microsoft.EntityFrameworkCore;
using WebObserver.CoreApi.Core.Entities;

namespace WebObserver.CoreApi.Infrastructure.Data;

/// <summary>
/// Базовый контекст с общей моделью данных для чтения и записи.
/// </summary>
public abstract class DbContextBase(DbContextOptions options) : DbContext(options)
{
    /// <summary>
    /// Пользователи.
    /// </summary>
    public DbSet<User> Users => Set<User>();

    /// <summary>
    /// Шаблоны.
    /// </summary>
    public DbSet<Template> Templates => Set<Template>();

    /// <summary>
    /// Отслеживаемые ресурсы.
    /// </summary>
    public DbSet<TrackedResource> TrackedResources => Set<TrackedResource>();

    /// <summary>
    /// Наблюдения.
    /// </summary>
    public DbSet<Observation> Observations => Set<Observation>();

    /// <summary>
    /// Различия.
    /// </summary>
    public DbSet<Diff> Diffs => Set<Diff>();

    /// <summary>
    /// Снимки файлов.
    /// </summary>
    public DbSet<FileSnapshot> FileSnapshots => Set<FileSnapshot>();

    /// <summary>
    /// Состояния роликов YouTube.
    /// </summary>
    public DbSet<VideoState> VideoStates => Set<VideoState>();

    /// <summary>
    /// Снимки плейлистов YouTube.
    /// </summary>
    public DbSet<PlaylistSnapshot> PlaylistSnapshots => Set<PlaylistSnapshot>();

    /// <summary>
    /// Ролики в снимках плейлистов.
    /// </summary>
    public DbSet<PlaylistSnapshotVideo> PlaylistSnapshotVideos => Set<PlaylistSnapshotVideo>();

    /// <summary>
    /// Недоступные ролики отслеживаемых плейлистов.
    /// </summary>
    public DbSet<PlaylistUnavailableVideo> PlaylistUnavailableVideos => Set<PlaylistUnavailableVideo>();

    /// <summary>
    /// Снимки элементов HTML-страниц.
    /// </summary>
    public DbSet<HtmlElementSnapshot> HtmlElementSnapshots => Set<HtmlElementSnapshot>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(DbContextBase).Assembly);
    }
}
