using Microsoft.AspNetCore.Mvc;

namespace WebObserver.CoreApi.Feature.Observations.List;

/// <summary>
/// Параметры запроса списка наблюдений.
/// </summary>
/// <param name="Page">Номер страницы, начиная с 1.</param>
/// <param name="PageSize">Размер страницы, от 1 до 100.</param>
public record ListObservationsRequest(
    [FromQuery(Name = "page")] int Page = 1, 
    [FromQuery(Name = "pageSize")] int PageSize = 20);
