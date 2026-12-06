namespace WebObserver.CoreApi.Core.Entities;

/// <summary>
/// Шаблон отслеживания, определяющий тип ресурса и поведение наблюдения.
/// </summary>
public class Template
{
    public int Id { get; init; }

    public required string Name { get; set; }

    public required string Description { get; set; }

    /// <summary>
    /// Поддерживает ли шаблон сохранение снапшотов в S3-хранилище.
    /// </summary>
    public bool SupportsStorage { get; set; }

    /// <summary>
    /// Дискриминатор типа отслеживаемого ресурса, создаваемого по шаблону (совпадает с дискриминатором TPH-иерархии).
    /// </summary>
    public required string Discriminator { get; set; }
}
