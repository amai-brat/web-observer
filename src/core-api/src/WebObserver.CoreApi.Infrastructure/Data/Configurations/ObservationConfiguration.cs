using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using WebObserver.CoreApi.Core.Entities;

namespace WebObserver.CoreApi.Infrastructure.Data.Configurations;

/// <summary>
/// Конфигурация сущности Observation.
/// </summary>
internal class ObservationConfiguration : IEntityTypeConfiguration<Observation>
{
    public void Configure(EntityTypeBuilder<Observation> builder)
    {
        builder.ToTable("observations");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .ValueGeneratedNever()
            .HasColumnName("id");

        builder.Property(x => x.TrackedResourceId)
            .HasColumnName("tracked_resource_id");

        builder.Property(x => x.OccuredAt)
            .HasColumnName("occured_at");

        builder.Property(x => x.SnapshotSummary)
            .HasColumnName("snapshot_summary")
            .HasColumnType("jsonb");

        builder.Property(x => x.DiffSummary)
            .HasColumnName("diff_summary")
            .HasColumnType("jsonb");

        builder.HasOne(x => x.TrackedResource)
            .WithMany()
            .HasForeignKey(x => x.TrackedResourceId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(x => new { x.TrackedResourceId, x.OccuredAt });
    }
}
