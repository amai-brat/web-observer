using FluentValidation;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using WebObserver.CoreApi.Core.Abstractions;
using WebObserver.CoreApi.Feature.Abstractions;
using WebObserver.CoreApi.Core.Entities;

namespace WebObserver.CoreApi.Feature.TrackedResources.Observations;

/// <summary>
/// Элемент списка наблюдений.
/// </summary>
public record ObservationListItem
{
    /// <summary>
    /// Идентификатор наблюдения.
    /// </summary>
    public required Guid Id { get; init; }

    /// <summary>
    /// Дата и время наблюдения.
    /// </summary>
    public required DateTimeOffset OccuredAt { get; init; }

    /// <summary>
    /// Краткая информация о снимке.
    /// </summary>
    public required SnapshotSummary SnapshotSummary { get; init; }

    /// <summary>
    /// Краткая информация о diff с предыдущим наблюдением.
    /// </summary>
    public DiffSummary? DiffSummary { get; init; }
}

/// <summary>
/// Страница списка наблюдений.
/// </summary>
public record ListObservationsResponse
{
    /// <summary>
    /// Элементы текущей страницы.
    /// </summary>
    public required IReadOnlyList<ObservationListItem> Items { get; init; }

    /// <summary>
    /// Номер страницы, начиная с 1.
    /// </summary>
    public required int Page { get; init; }

    /// <summary>
    /// Размер страницы.
    /// </summary>
    public required int PageSize { get; init; }

    /// <summary>
    /// Общее количество наблюдений.
    /// </summary>
    public required int TotalCount { get; init; }
}

/// <summary>
/// Валидатор параметров пагинации наблюдений.
/// </summary>
public class ListObservationsRequestValidator : AbstractValidator<ListObservationsRequest>
{
    public ListObservationsRequestValidator()
    {
        RuleFor(x => x.Page)
            .InclusiveBetween(1, int.MaxValue);

        RuleFor(x => x.PageSize)
            .InclusiveBetween(1, 100);
    }
}

/// <summary>
/// Параметры запроса списка наблюдений.
/// </summary>
public record ListObservationsRequest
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
            .Produces<ListObservationsResponse>(StatusCodes.Status200OK)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .WithSummary("Список наблюдений отслеживаемого ресурса.")
            .WithDescription("Возвращает страницу списка наблюдений отслеживаемого ресурса с краткой информацией о снимках и diff.");
    }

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
