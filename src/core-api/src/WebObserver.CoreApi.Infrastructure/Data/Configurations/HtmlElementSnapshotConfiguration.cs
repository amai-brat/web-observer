using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using WebObserver.CoreApi.Core.Entities;

namespace WebObserver.CoreApi.Infrastructure.Data.Configurations;

/// <summary>
/// Конфигурация снапшота элемента HTML-страницы.
/// </summary>
internal class HtmlElementSnapshotConfiguration : IEntityTypeConfiguration<HtmlElementSnapshot>
{
    public void Configure(EntityTypeBuilder<HtmlElementSnapshot> builder)
    {
        builder.ToTable("html_element_snapshots");

        builder.HasKey(x => x.ObservationId);

        builder.Property(x => x.ObservationId)
            .HasColumnName("observation_id");

        builder.Property(x => x.InnerHtml)
            .HasColumnName("inner_html");

        builder.Property(x => x.OuterHtml)
            .HasColumnName("outer_html");

        builder.Property(x => x.TextContent)
            .HasColumnName("text_content");

        builder.HasOne(x => x.Observation)
            .WithOne()
            .HasForeignKey<HtmlElementSnapshot>(x => x.ObservationId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
