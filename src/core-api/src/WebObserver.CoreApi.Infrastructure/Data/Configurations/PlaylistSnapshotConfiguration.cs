using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using WebObserver.CoreApi.Core.Entities;

namespace WebObserver.CoreApi.Infrastructure.Data.Configurations;

/// <summary>
/// Конфигурация снапшота плейлиста YouTube.
/// </summary>
internal class PlaylistSnapshotConfiguration : IEntityTypeConfiguration<PlaylistSnapshot>
{
    public void Configure(EntityTypeBuilder<PlaylistSnapshot> builder)
    {
        builder.ToTable("playlist_snapshots");

        builder.HasKey(x => x.ObservationId);

        builder.Property(x => x.ObservationId)
            .HasColumnName("observation_id");

        builder.HasOne(x => x.Observation)
            .WithOne()
            .HasForeignKey<PlaylistSnapshot>(x => x.ObservationId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(x => x.Videos)
            .WithOne(x => x.Snapshot)
            .HasForeignKey(x => x.ObservationId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
