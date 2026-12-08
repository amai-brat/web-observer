using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using WebObserver.CoreApi.Core.Entities;

namespace WebObserver.CoreApi.Infrastructure.Data.Configurations;

/// <summary>
/// Конфигурация сущности FileSnapshot с ключом по идентификатору наблюдения.
/// </summary>
internal class FileSnapshotConfiguration : IEntityTypeConfiguration<FileSnapshot>
{
    public void Configure(EntityTypeBuilder<FileSnapshot> builder)
    {
        builder.ToTable("file_snapshots");

        builder.HasKey(x => x.ObservationId);

        builder.Property(x => x.ObservationId)
            .HasColumnName("observation_id");

        builder.Property(x => x.Etag)
            .HasColumnName("etag")
            .HasMaxLength(256);

        builder.Property(x => x.Sha256Sum)
            .HasColumnName("sha256sum")
            .HasMaxLength(128);

        builder.Property(x => x.Length)
            .HasColumnName("length");

        builder.Property(x => x.ObjectKey)
            .HasColumnName("object_key")
            .HasMaxLength(1024);

        builder.HasOne(x => x.Observation)
            .WithOne()
            .HasForeignKey<FileSnapshot>(x => x.ObservationId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
