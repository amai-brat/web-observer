using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using WebObserver.CoreApi.Core.Entities;

namespace WebObserver.CoreApi.Infrastructure.Data.Configurations;

/// <summary>
/// Конфигурация ролика в снапшоте плейлиста.
/// </summary>
internal class PlaylistSnapshotVideoConfiguration : IEntityTypeConfiguration<PlaylistSnapshotVideo>
{
    public void Configure(EntityTypeBuilder<PlaylistSnapshotVideo> builder)
    {
        builder.ToTable("playlist_snapshot_videos");

        builder.HasKey(x => new { x.ObservationId, x.Position });

        builder.Property(x => x.ObservationId)
            .HasColumnName("observation_id");

        builder.Property(x => x.Position)
            .HasColumnName("position");

        builder.Property(x => x.VideoStateId)
            .HasColumnName("video_state_id");

        builder.HasOne(x => x.Snapshot)
            .WithMany(x => x.Videos)
            .HasForeignKey(x => x.ObservationId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.VideoState)
            .WithMany()
            .HasForeignKey(x => x.VideoStateId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => x.VideoStateId);
    }
}
