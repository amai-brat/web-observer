using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using WebObserver.CoreApi.Core.Entities;

namespace WebObserver.CoreApi.Infrastructure.Data.Configurations;

/// <summary>
/// Конфигурация сущности Diff с составным ключом из двух наблюдений.
/// </summary>
internal class DiffConfiguration : IEntityTypeConfiguration<Diff>
{
    public void Configure(EntityTypeBuilder<Diff> builder)
    {
        builder.ToTable("diffs");

        builder.HasKey(x => new { x.FirstObservationId, x.SecondObservationId });

        builder.Property(x => x.FirstObservationId)
            .HasColumnName("first_observation_id");

        builder.Property(x => x.SecondObservationId)
            .HasColumnName("second_observation_id");

        builder.Property(x => x.Payload)
            .HasColumnName("payload")
            .HasColumnType("jsonb");

        builder.HasOne(x => x.FirstObservation)
            .WithMany()
            .HasForeignKey(x => x.FirstObservationId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.SecondObservation)
            .WithMany()
            .HasForeignKey(x => x.SecondObservationId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
