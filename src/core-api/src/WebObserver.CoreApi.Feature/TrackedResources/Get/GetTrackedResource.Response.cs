using System.Text.Json.Serialization;

namespace WebObserver.CoreApi.Feature.TrackedResources.Get;

/// <summary>
/// Базовый полиморфный ответ с отслеживаемым ресурсом.
/// </summary>
[JsonPolymorphic(TypeDiscriminatorPropertyName = "$type")]
[JsonDerivedType(typeof(FileGetTrackedResourceResponse), "file")]
public abstract class GetTrackedResourceResponse
{
    /// <summary>
    /// Идентификатор ресурса.
    /// </summary>
    public required Guid Id { get; init; }

    /// <summary>
    /// Идентификатор шаблона.
    /// </summary>
    public required int TemplateId { get; init; }

    /// <summary>
    /// Cron-выражение расписания наблюдений.
    /// </summary>
    public required string CronExpression { get; init; }

    /// <summary>
    /// Дата и время начала отслеживания.
    /// </summary>
    public required DateTimeOffset StartedAt { get; init; }

    /// <summary>
    /// Дата и время завершения отслеживания.
    /// </summary>
    public DateTimeOffset? EndedAt { get; init; }

    /// <summary>
    /// Дата и время последнего изменения ресурса.
    /// </summary>
    public DateTimeOffset? LastChangeAt { get; init; }

    /// <summary>
    /// Дата и время последнего наблюдения.
    /// </summary>
    public DateTimeOffset? LastObservationAt { get; init; }

    /// <summary>
    /// Дата и время следующего планового наблюдения.
    /// </summary>
    public DateTimeOffset? NextRunAt { get; init; }

    /// <summary>
    /// Сохранять ли снапшоты в S3.
    /// </summary>
    public bool? SaveToStorage { get; init; }
}

/// <summary>
/// Ответ с отслеживанием файла в интернете.
/// </summary>
public class FileGetTrackedResourceResponse : GetTrackedResourceResponse
{
    /// <summary>
    /// URL отслеживаемого файла.
    /// </summary>
    public required string FileUrl { get; init; }
}
