namespace WebObserver.CoreApi.Core.Entities;

/// <summary>
/// Шаблон отслеживания, определяющий тип ресурса и поведение наблюдения.
/// </summary>
public class Template
{
    /// <summary>
    /// Идентификатор шаблона.
    /// </summary>
    public int Id { get; init; }

    /// <summary>
    /// Название шаблона.
    /// </summary>
    public required string Name { get; set; }

    /// <summary>
    /// Описание шаблона.
    /// </summary>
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
