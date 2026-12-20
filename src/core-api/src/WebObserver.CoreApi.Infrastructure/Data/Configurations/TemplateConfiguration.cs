using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using WebObserver.CoreApi.Core.Entities;

namespace WebObserver.CoreApi.Infrastructure.Data.Configurations;

/// <summary>
/// Конфигурация сущности Template с сидированием шаблонов.
/// </summary>
internal class TemplateConfiguration : IEntityTypeConfiguration<Template>
{
    public void Configure(EntityTypeBuilder<Template> builder)
    {
        builder.ToTable("templates");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .HasColumnName("id");

        builder.Property(x => x.Name)
            .HasColumnName("name")
            .HasMaxLength(256);

        builder.Property(x => x.Description)
            .HasColumnName("description")
            .HasMaxLength(2048);

        builder.Property(x => x.SupportsStorage)
            .HasColumnName("supports_storage");

        builder.Property(x => x.Discriminator)
            .HasColumnName("discriminator")
            .HasMaxLength(64);

        builder.HasData(
            new Template
            {
                Id = 1,
                Name = "Файл в интернете",
                Description = "Отслеживание файла по URL: фиксирует изменения содержимого, размера и etag.",
                SupportsStorage = true,
                Discriminator = "file",
            },
            new Template
            {
                Id = 2,
                Name = "Плейлист YouTube",
                Description = "Отслеживание плейлиста YouTube: добавленные, удалённые, изменённые и ставшие недоступными ролики.",
                SupportsStorage = false,
                Discriminator = "youtube_playlist",
            },
            new Template
            {
                Id = 3,
                Name = "Элемент HTML",
                Description = "Отслеживание элемента HTML-страницы по XPath: фиксирует изменения разметки и текста. Страница загружается без выполнения JavaScript.",
                SupportsStorage = false,
                Discriminator = "html_element",
            });
    }
}
