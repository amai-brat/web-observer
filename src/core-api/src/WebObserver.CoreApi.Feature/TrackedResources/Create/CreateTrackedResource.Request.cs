using System.Text.Json.Serialization;

namespace WebObserver.CoreApi.Feature.TrackedResources.Create;

/// <summary>
/// Базовый полиморфный запрос создания отслеживаемого ресурса.
/// </summary>
[JsonPolymorphic(TypeDiscriminatorPropertyName = "$type")]
[JsonDerivedType(typeof(CreateFileTrackedResourceRequest), "file")]
public abstract class CreateTrackedResourceRequest
{
    /// <summary>
    /// Идентификатор шаблона отслеживания.
    /// </summary>
    public required int TemplateId { get; init; }

    /// <summary>
    /// Cron-выражение расписания наблюдений.
    /// </summary>
    public required string CronExpression { get; init; }

    /// <summary>
    /// Сохранять ли снапшоты в S3. Null означает значение по умолчанию из шаблона.
    /// </summary>
    public bool? SaveToStorage { get; init; }
}

/// <summary>
/// Запрос создания отслеживания файла в интернете.
/// </summary>
public class CreateFileTrackedResourceRequest : CreateTrackedResourceRequest
{
    /// <summary>
    /// URL отслеживаемого файла.
    /// </summary>
    public required string FileUrl { get; init; }
}
