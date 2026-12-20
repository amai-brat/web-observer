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
    /// Дискриминатор типа отслеживаемого ресурса, создаваемого по шаблону.
    /// </summary>
    public required string Discriminator { get; set; }

    /// <summary>
    /// Код триггера шаблона, при срабатывании которого пользователь получает email.
    /// </summary>
    public required string Trigger { get; set; }

    /// <summary>
    /// Человекочитаемое описание триггера шаблона.
    /// </summary>
    public required string TriggerDescription { get; set; }
}
