using WebObserver.CoreApi.Core.Abstractions;

namespace WebObserver.CoreApi.Core.Entities;

/// <summary>
/// Снапшот элемента HTML-страницы. Если элемент не найден, все значения равны null.
/// </summary>
public class HtmlElementSnapshot : ISnapshot
{
    /// <inheritdoc/>
    public Guid ObservationId { get; init; }

    /// <inheritdoc/>
    public Observation? Observation { get; init; }

    /// <summary>
    /// Разметка внутри элемента.
    /// </summary>
    public string? InnerHtml { get; init; }

    /// <summary>
    /// Разметка элемента вместе с его тегом.
    /// </summary>
    public string? OuterHtml { get; init; }

    /// <summary>
    /// Текстовое содержимое элемента.
    /// </summary>
    public string? TextContent { get; init; }
}
