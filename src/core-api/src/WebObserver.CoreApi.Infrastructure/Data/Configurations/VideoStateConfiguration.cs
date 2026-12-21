using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using WebObserver.CoreApi.Core.Entities;

namespace WebObserver.CoreApi.Infrastructure.Data.Configurations;

/// <summary>
/// Конфигурация состояния ролика YouTube.
/// </summary>
internal class VideoStateConfiguration : IEntityTypeConfiguration<VideoState>
{
    public void Configure(EntityTypeBuilder<VideoState> builder)
    {
        builder.ToTable("video_states");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .ValueGeneratedNever()
            .HasColumnName("id");

        builder.Property(x => x.SavedAt)
            .HasColumnName("saved_at");

        builder.Property(x => x.VideoId)
            .HasColumnName("video_id")
            .HasMaxLength(64);

        builder.Property(x => x.Title)
            .HasColumnName("title")
            .HasMaxLength(1024);

        builder.Property(x => x.Description)
            .HasColumnName("description");

        builder.Property(x => x.ThumbnailUrl)
            .HasColumnName("thumbnail_url")
            .HasMaxLength(2048);

        builder.Property(x => x.PublishedAt)
            .HasColumnName("published_at");

        builder.Property(x => x.VideoOwnerChannelTitle)
            .HasColumnName("video_owner_channel_title")
            .HasMaxLength(512);

        builder.Property(x => x.Status)
            .HasColumnName("status")
            .HasMaxLength(64);

        builder.HasIndex(x => new { x.VideoId, x.SavedAt });
    }
}
