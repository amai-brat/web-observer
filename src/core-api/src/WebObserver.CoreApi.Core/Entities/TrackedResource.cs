namespace WebObserver.CoreApi.Core.Entities;

/// <summary>
/// Отслеживаемый ресурс. Базовый класс иерархии TPH с дискриминатором по типу шаблона.
/// </summary>
public abstract class TrackedResource
{
    /// <summary>
    /// Идентификатор отслеживаемого ресурса.
    /// </summary>
    public Guid Id { get; init; } = Guid.CreateVersion7();

    /// <summary>
    /// Идентификатор владельца ресурса.
    /// </summary>
    public Guid UserId { get; init; }

    /// <summary>
    /// Владелец ресурса.
    /// </summary>
    public User? User { get; init; }

    /// <summary>
    /// Идентификатор шаблона отслеживания.
    /// </summary>
    public int TemplateId { get; init; }

    /// <summary>
    /// Шаблон отслеживания.
    /// </summary>
    public Template? Template { get; init; }

    /// <summary>
    /// Момент начала отслеживания.
    /// </summary>
    public DateTimeOffset StartedAt { get; init; } = DateTimeOffset.UtcNow;

    /// <summary>
    /// Момент окончания отслеживания.
    /// </summary>
    public DateTimeOffset? EndedAt { get; set; }

    /// <summary>
    /// Момент последнего изменения ресурса.
    /// </summary>
    public DateTimeOffset? LastChangeAt { get; set; }

    /// <summary>
    /// Момент последнего наблюдения за ресурсом.
    /// </summary>
    public DateTimeOffset? LastObservationAt { get; set; }

    /// <summary>
    /// Cron-выражение расписания наблюдения.
    /// </summary>
    public required string CronExpression { get; set; }

    /// <summary>
    /// Идентификатор блокировки, назначаемой сервисом-наблюдателем при взятии ресурса в работу.
    /// </summary>
    public string? LockId { get; set; }

    /// <summary>
    /// Время, до которого блокировка удерживается.
    /// </summary>
    public DateTimeOffset? LockedUntil { get; set; }

    /// <summary>
    /// Момент следующего планового наблюдения, вычисленный по cron-выражению.
    /// Используется коллектором для выборки задач, у которых подошёл срок.
    /// </summary>
    public DateTimeOffset? NextRunAt { get; set; }

    /// <summary>
    /// Количество последовательных неудачных наблюдений. Используется для экспоненциального backoff.
    /// </summary>
    public int ConsecutiveFailures { get; set; }

    /// <summary>
    /// Сохранять ли снапшоты в S3-хранилище.
    /// </summary>
    public bool? SaveToStorage { get; set; }

    /// <summary>
    /// Флаг мягкого удаления.
    /// </summary>
    public bool IsDeleted { get; set; }
}
