using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using WebObserver.CoreApi.Core.Entities;

namespace WebObserver.CoreApi.Infrastructure.Data.Configurations;

/// <summary>
/// Конфигурация недоступного ролика отслеживаемого плейлиста.
/// </summary>
internal class PlaylistUnavailableVideoConfiguration : IEntityTypeConfiguration<PlaylistUnavailableVideo>
{
    public void Configure(EntityTypeBuilder<PlaylistUnavailableVideo> builder)
    {
        builder.ToTable("playlist_unavailable_videos");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .ValueGeneratedNever()
            .HasColumnName("id");

        builder.Property(x => x.TrackedResourceId)
            .HasColumnName("tracked_resource_id");

        builder.Property(x => x.VideoId)
            .HasColumnName("video_id")
            .HasMaxLength(64);

        builder.Property(x => x.SavedVideoStateId)
            .HasColumnName("saved_video_state_id");

        builder.Property(x => x.CurrentVideoStateId)
            .HasColumnName("current_video_state_id");

        builder.HasOne(x => x.SavedVideoState)
            .WithMany()
            .HasForeignKey(x => x.SavedVideoStateId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.CurrentVideoState)
            .WithMany()
            .HasForeignKey(x => x.CurrentVideoStateId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => new { x.TrackedResourceId, x.VideoId })
            .IsUnique();
    }
}
