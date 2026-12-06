using System.Text.Json.Serialization;
using WebObserver.CoreApi.Core.Entities;

namespace WebObserver.CoreApi.Feature.TrackedResources;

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

/// <summary>
/// Базовый полиморфный ответ с отслеживаемым ресурсом.
/// </summary>
[JsonPolymorphic(TypeDiscriminatorPropertyName = "$type")]
[JsonDerivedType(typeof(FileTrackedResourceResponse), "file")]
public abstract class TrackedResourceResponse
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
    /// Сохранять ли снапшоты в S3.
    /// </summary>
    public bool? SaveToStorage { get; init; }
}

/// <summary>
/// Ответ с отслеживанием файла в интернете.
/// </summary>
public class FileTrackedResourceResponse : TrackedResourceResponse
{
    /// <summary>
    /// URL отслеживаемого файла.
    /// </summary>
    public required string FileUrl { get; init; }
}

/// <summary>
/// Ответ на создание отслеживаемого ресурса.
/// </summary>
public record CreateTrackedResourceResponse
{
    /// <summary>
    /// Идентификатор созданного ресурса.
    /// </summary>
    public required Guid Id { get; init; }
}

/// <summary>
/// Маппинг сущностей отслеживаемых ресурсов в DTO ответов.
/// </summary>
public static class TrackedResourceMapper
{
    /// <summary>
    /// Преобразует сущность в полиморфный DTO ответа.
    /// </summary>
    public static TrackedResourceResponse ToResponse(this TrackedResource resource)
    {
        return resource switch
        {
            FileTrackedResource file => new FileTrackedResourceResponse
            {
                Id = file.Id,
                TemplateId = file.TemplateId,
                CronExpression = file.CronExpression,
                StartedAt = file.StartedAt,
                EndedAt = file.EndedAt,
                LastChangeAt = file.LastChangeAt,
                LastObservationAt = file.LastObservationAt,
                SaveToStorage = file.SaveToStorage,
                FileUrl = file.FileUrl,
            },
            _ => throw new NotSupportedException($"Тип ресурса '{resource.GetType().Name}' не поддерживается."),
        };
    }
}
