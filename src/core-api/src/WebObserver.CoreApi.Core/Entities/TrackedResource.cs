namespace WebObserver.CoreApi.Core.Entities;

/// <summary>
/// Отслеживаемый ресурс. Базовый класс иерархии TPH с дискриминатором по типу шаблона.
/// </summary>
public abstract class TrackedResource
{
    public Guid Id { get; init; } = Guid.CreateVersion7();

    public Guid UserId { get; init; }

    public User? User { get; init; }

    public int TemplateId { get; init; }

    public Template? Template { get; init; }

    public DateTimeOffset StartedAt { get; init; } = DateTimeOffset.UtcNow;

    public DateTimeOffset? EndedAt { get; set; }

    public DateTimeOffset? LastChangeAt { get; set; }

    public DateTimeOffset? LastObservationAt { get; set; }

    public required string CronExpression { get; set; }

    /// <summary>
    /// Идентификатор блокировки, назначаемой сервисом-наблюдателем при взятии ресурса в работу.
    /// </summary>
    public string? LockId { get; set; }

    public DateTimeOffset? LockedUntil { get; set; }

    /// <summary>
    /// Сохранять ли снапшоты в S3-хранилище. Null означает значение по умолчанию из шаблона.
    /// </summary>
    public bool? SaveToStorage { get; set; }

    /// <summary>
    /// Флаг мягкого удаления.
    /// </summary>
    public bool IsDeleted { get; set; }
}
