using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using WebObserver.CoreApi.Core.Abstractions;
using WebObserver.CoreApi.Core.Entities;
using WebObserver.CoreApi.Feature.Abstractions;

namespace WebObserver.CoreApi.Feature.Observations.List;

/// <summary>
/// Возвращает страницу списка наблюдений отслеживаемого ресурса.
/// </summary>
public class ListObservationsEndpoint : EndpointBase
{
    /// <inheritdoc />
    public override string Name => "ListObservations";

    /// <inheritdoc />
    protected override RouteHandlerBuilder MapEndpointCore(IEndpointRouteBuilder app)
    {
        return app.MapGet("tracked-resources/{id:guid}/observations", HandleAsync)
            .AddEndpointFilter<ValidationFilter<ListObservationsRequest>>()
            .Produces<ListObservationsResponse>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .WithSummary("Список наблюдений отслеживаемого ресурса.")
            .WithDescription("Возвращает страницу списка наблюдений отслеживаемого ресурса с краткой информацией о снимках и diff.");
    }

    /// <summary>
    /// Возвращает страницу списка наблюдений отслеживаемого ресурса.
    /// </summary>
    /// <param name="id">Идентификатор отслеживаемого ресурса.</param>
    /// <param name="request">Параметры пагинации.</param>
    /// <param name="dbContext">Контекст чтения.</param>
    /// <param name="currentUser">Текущий пользователь.</param>
    /// <param name="cancellationToken">Токен отмены.</param>
    /// <returns>Страница списка наблюдений.</returns>
    private static async Task<IResult> HandleAsync(
        [FromRoute] Guid id,
        [AsParameters] ListObservationsRequest request,
        [FromServices] IReadDbContext dbContext,
        [FromServices] ICurrentUser currentUser,
        CancellationToken cancellationToken)
    {
        bool resourceExists = await dbContext.TrackedResources
            .AsNoTracking()
            .AnyAsync(r => r.Id == id && r.UserId == currentUser.Id && !r.IsDeleted, cancellationToken);
        if (!resourceExists)
        {
            return TypedResults.Problem(
                statusCode: StatusCodes.Status404NotFound,
                title: "Ресурс не найден.",
                detail: $"Отслеживаемый ресурс с идентификатором {id} не найден.");
        }

        IQueryable<Observation> query = dbContext.Observations
            .AsNoTracking()
            .Where(o => o.TrackedResourceId == id);

        int totalCount = await query.CountAsync(cancellationToken);

        // Сортировка по Id, а не по OccuredAt: Guid v7 время-упорядочен, поэтому порядок совпадает
        // с хронологическим, и сортировка работает одинаково в PostgreSQL и SQLite.
        List<ObservationListItem> items = await query
            .OrderByDescending(o => o.Id)
            .Skip((request.Page - 1) * request.PageSize)
            .Take(request.PageSize)
            .Select(o => new ObservationListItem
            {
                Id = o.Id,
                OccuredAt = o.OccuredAt,
                SnapshotSummary = o.SnapshotSummary,
                DiffSummary = o.DiffSummary,
            })
            .ToListAsync(cancellationToken);

        return TypedResults.Ok(new ListObservationsResponse
        {
            Items = items,
            Page = request.Page,
            PageSize = request.PageSize,
            TotalCount = totalCount,
        });
    }
}
