using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using WebObserver.CoreApi.Core.Abstractions;
using WebObserver.CoreApi.Feature.Abstractions;
using WebObserver.CoreApi.Core.Entities;

namespace WebObserver.CoreApi.Feature.TrackedResources.List;

/// <summary>
/// Возвращает страницу списка отслеживаемых ресурсов текущего пользователя.
/// </summary>
public class ListTrackedResourcesEndpoint : EndpointBase
{
    /// <inheritdoc />
    public override string Name => "ListTrackedResources";

    /// <inheritdoc />
    protected override RouteHandlerBuilder MapEndpointCore(IEndpointRouteBuilder app)
    {
        return app.MapGet("tracked-resources", HandleAsync)
            .AddEndpointFilter<ValidationFilter<ListTrackedResourcesRequest>>()
            .Produces<ListTrackedResourcesResponse>()
            .ProducesValidationProblem()
            .WithSummary("Список отслеживаемых ресурсов.")
            .WithDescription("Возвращает страницу списка отслеживаемых ресурсов текущего пользователя.");
    }

    /// <summary>
    /// Возвращает страницу списка отслеживаемых ресурсов текущего пользователя.
    /// </summary>
    /// <param name="request">Параметры пагинации.</param>
    /// <param name="dbContext">Контекст чтения из базы данных.</param>
    /// <param name="currentUser">Текущий пользователь.</param>
    /// <param name="cancellationToken">Токен отмены операции.</param>
    /// <returns>Страница списка отслеживаемых ресурсов.</returns>
    private static async Task<IResult> HandleAsync(
        [AsParameters] ListTrackedResourcesRequest request,
        [FromServices] IReadDbContext dbContext,
        [FromServices] ICurrentUser currentUser,
        CancellationToken cancellationToken)
    {
        IQueryable<TrackedResource> query = dbContext.TrackedResources
            .AsNoTracking()
            .Where(r => r.UserId == currentUser.Id && !r.IsDeleted);

        int totalCount = await query.CountAsync(cancellationToken);

        // Сортировка по Id, а не по StartedAt: Guid v7 время-упорядочен, поэтому порядок совпадает
        // с хронологическим, и сортировка работает одинаково в PostgreSQL и SQLite.
        List<TrackedResourceListItem> items = await query
            .OrderByDescending(r => r.Id)
            .Skip((request.Page - 1) * request.PageSize)
            .Take(request.PageSize)
            .Select(r => new TrackedResourceListItem
            {
                Id = r.Id,
                TemplateId = r.TemplateId,
                CronExpression = r.CronExpression,
                StartedAt = r.StartedAt,
                EndedAt = r.EndedAt,
                LastObservationAt = r.LastObservationAt,
            })
            .ToListAsync(cancellationToken);

        return TypedResults.Ok(new ListTrackedResourcesResponse
        {
            Items = items,
            Page = request.Page,
            PageSize = request.PageSize,
            TotalCount = totalCount,
        });
    }
}
