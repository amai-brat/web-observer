using WebObserver.CoreApi.Core.Entities;

namespace WebObserver.CoreApi.Core.Abstractions;

/// <summary>
/// Снапшот.
/// </summary>
public interface ISnapshot
{
    /// <summary>
    /// Идентификатор наблюдения, к которому относится снапшот.
    /// </summary>
    public Guid ObservationId { get; init; }

    /// <summary>
    /// Наблюдение, к которому относится снапшот.
    /// </summary>
    public Observation? Observation { get; init; }
}
