using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using WebObserver.CoreApi.Core.Entities;

namespace WebObserver.CoreApi.Infrastructure.Data.Configurations;

/// <summary>
/// Конфигурация иерархии TPH сущности TrackedResource.
/// </summary>
internal class TrackedResourceConfiguration : IEntityTypeConfiguration<TrackedResource>
{
    public void Configure(EntityTypeBuilder<TrackedResource> builder)
    {
        builder.ToTable("tracked_resources");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .ValueGeneratedNever()
            .HasColumnName("id");

        builder.Property(x => x.UserId)
            .HasColumnName("user_id");

        builder.Property(x => x.TemplateId)
            .HasColumnName("template_id");

        builder.Property(x => x.StartedAt)
            .HasColumnName("started_at");

        builder.Property(x => x.EndedAt)
            .HasColumnName("ended_at");

        builder.Property(x => x.LastChangeAt)
            .HasColumnName("last_change_at");

        builder.Property(x => x.LastObservationAt)
            .HasColumnName("last_observation_at");

        builder.Property(x => x.CronExpression)
            .HasColumnName("cron_expression")
            .HasMaxLength(128);

        builder.Property(x => x.LockId)
            .HasColumnName("lock_id")
            .HasMaxLength(128);

        builder.Property(x => x.LockedUntil)
            .HasColumnName("locked_until");

        builder.Property(x => x.NextRunAt)
            .HasColumnName("next_run_at");

        builder.Property(x => x.ConsecutiveFailures)
            .HasColumnName("consecutive_failures")
            .HasDefaultValue(0);

        builder.Property(x => x.SaveToStorage)
            .HasColumnName("save_to_storage");

        builder.Property(x => x.IsDeleted)
            .HasColumnName("is_deleted");

        builder.HasDiscriminator<string>("discriminator")
            .HasValue<FileTrackedResource>("file")
            .HasValue<YoutubePlaylistTrackedResource>("youtube_playlist")
            .HasValue<HtmlElementTrackedResource>("html_element");

        builder.Property<string>("discriminator")
            .HasColumnName("discriminator")
            .HasMaxLength(64);

        builder.HasOne(x => x.User)
            .WithMany()
            .HasForeignKey(x => x.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Template)
            .WithMany()
            .HasForeignKey(x => x.TemplateId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => x.UserId);

        // Частичный индекс по сроку следующего запуска: коллектор выбирает только активные задачи.
        builder.HasIndex(x => x.NextRunAt)
            .HasDatabaseName("ix_tracked_resources_due")
            .HasFilter("is_deleted = false AND ended_at IS NULL");
    }
}

/// <summary>
/// Конфигурация наследника TPH для отслеживания файлов.
/// </summary>
internal class FileTrackedResourceConfiguration : IEntityTypeConfiguration<FileTrackedResource>
{
    public void Configure(EntityTypeBuilder<FileTrackedResource> builder)
    {
        builder.Property(x => x.FileUrl)
            .HasColumnName("file_url")
            .HasMaxLength(2048);
    }
}

/// <summary>
/// Конфигурация наследника TPH для отслеживания плейлистов YouTube.
/// </summary>
internal class YoutubePlaylistTrackedResourceConfiguration : IEntityTypeConfiguration<YoutubePlaylistTrackedResource>
{
    public void Configure(EntityTypeBuilder<YoutubePlaylistTrackedResource> builder)
    {
        builder.Property(x => x.PlaylistUrl)
            .HasColumnName("playlist_url")
            .HasMaxLength(2048);

        builder.Property(x => x.PlaylistName)
            .HasColumnName("playlist_name")
            .HasMaxLength(512);

        builder.HasMany(x => x.UnavailableVideos)
            .WithOne(x => x.TrackedResource)
            .HasForeignKey(x => x.TrackedResourceId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

/// <summary>
/// Конфигурация наследника TPH для отслеживания элементов HTML-страниц.
/// </summary>
internal class HtmlElementTrackedResourceConfiguration : IEntityTypeConfiguration<HtmlElementTrackedResource>
{
    public void Configure(EntityTypeBuilder<HtmlElementTrackedResource> builder)
    {
        builder.Property(x => x.PageUrl)
            .HasColumnName("page_url")
            .HasMaxLength(2048);

        builder.Property(x => x.XPath)
            .HasColumnName("xpath")
            .HasMaxLength(2048);
    }
}
