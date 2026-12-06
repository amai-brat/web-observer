using Microsoft.AspNetCore.Mvc;

namespace WebObserver.CoreApi.Feature.TrackedResources.List;

/// <summary>
/// Параметры запроса списка отслеживаемых ресурсов.
/// </summary>
public record ListTrackedResourcesRequest
{
    /// <summary>
    /// Номер страницы, начиная с 1.
    /// </summary>
    [FromQuery(Name = "page")]
    public int Page { get; init; } = 1;

    /// <summary>
    /// Размер страницы, от 1 до 100.
    /// </summary>
    [FromQuery(Name = "pageSize")]
    public int PageSize { get; init; } = 20;
}
