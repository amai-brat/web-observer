using System.Reflection;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using WebObserver.CoreApi.Core.Entities;

namespace WebObserver.CoreApi.Infrastructure.Data;

/// <summary>
/// Базовый контекст с общей моделью данных для чтения и записи.
/// </summary>
public abstract class DbContextBase(DbContextOptions options) : DbContext(options)
{
    private static readonly JsonSerializerOptions JsonOptions = new();

    /// <summary>
    /// Пользователи.
    /// </summary>
    public DbSet<User> Users => Set<User>();

    /// <summary>
    /// Шаблоны.
    /// </summary>
    public DbSet<Template> Templates => Set<Template>();

    /// <summary>
    /// Отслеживаемые ресурсы.
    /// </summary>
    public DbSet<TrackedResource> TrackedResources => Set<TrackedResource>();

    /// <summary>
    /// Наблюдения.
    /// </summary>
    public DbSet<Observation> Observations => Set<Observation>();

    /// <summary>
    /// Различия.
    /// </summary>
    public DbSet<Diff> Diffs => Set<Diff>();

    /// <summary>
    /// Снимки файлов.
    /// </summary>
    public DbSet<FileSnapshot> FileSnapshots => Set<FileSnapshot>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(DbContextBase).Assembly);

        // SQLite (используется в интеграционных тестах) не поддерживает jsonb.
        if (Database.ProviderName == "Microsoft.EntityFrameworkCore.Sqlite")
        {
            MapJsonColumnsAsText(modelBuilder);
        }
    }

    /// <summary>
    /// Заменяет jsonb-колонки на текстовые с JSON-конвертером значений.
    /// </summary>
    private static void MapJsonColumnsAsText(ModelBuilder modelBuilder)
    {
        foreach (IMutableEntityType entityType in modelBuilder.Model.GetEntityTypes())
        {
            foreach (IMutableProperty property in entityType.GetProperties())
            {
                if (property.GetColumnType() != "jsonb")
                {
                    continue;
                }

                property.SetColumnType("text");
                property.SetValueConverter(CreateJsonConverter(property.ClrType));
            }
        }
    }

    /// <summary>
    /// Создаёт JSON-конвертер для указанного типа CLR.
    /// </summary>
    private static ValueConverter CreateJsonConverter(Type clrType) =>
        (ValueConverter)typeof(DbContextBase)
            .GetMethod(nameof(CreateJsonConverterCore), BindingFlags.NonPublic | BindingFlags.Static)!
            .MakeGenericMethod(clrType)
            .Invoke(null, null)!;

    private static ValueConverter<T, string> CreateJsonConverterCore<T>() =>
        new(
            value => JsonSerializer.Serialize(value, typeof(T), JsonOptions),
            json => JsonSerializer.Deserialize<T>(json, JsonOptions)!);
}
