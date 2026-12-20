namespace WebObserver.CoreApi.Feature.Templates.GetTemplates;

/// <summary>
/// Шаблон отслеживания в ответе.
/// </summary>
public record TemplateDto
{
    /// <summary>
    /// Идентификатор шаблона.
    /// </summary>
    public required int Id { get; init; }

    /// <summary>
    /// Название шаблона.
    /// </summary>
    public required string Name { get; init; }

    /// <summary>
    /// Описание шаблона.
    /// </summary>
    public required string Description { get; init; }

    /// <summary>
    /// Поддерживает ли шаблон сохранение содержимого в S3.
    /// </summary>
    public required bool SupportsStorage { get; init; }

    /// <summary>
    /// Дискриминатор типа отслеживаемого ресурса, создаваемого по шаблону.
    /// </summary>
    public required string Discriminator { get; init; }

    /// <summary>
    /// Код триггера шаблона.
    /// </summary>
    public required string Trigger { get; init; }

    /// <summary>
    /// Человекочитаемое описание триггера шаблона.
    /// </summary>
    public required string TriggerDescription { get; init; }
}

/// <summary>
/// Список шаблонов отслеживания.
/// </summary>
public record GetTemplatesResponse
{
    /// <summary>
    /// Доступные шаблоны.
    /// </summary>
    public required IReadOnlyList<TemplateDto> Templates { get; init; }
}
