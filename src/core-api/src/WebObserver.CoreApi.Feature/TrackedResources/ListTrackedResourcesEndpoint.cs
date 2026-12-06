using FluentValidation;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using WebObserver.CoreApi.Core.Abstractions;
using WebObserver.CoreApi.Feature.Abstractions;
using WebObserver.CoreApi.Core.Entities;

namespace WebObserver.CoreApi.Feature.TrackedResources;

/// <summary>
/// Элемент списка отслеживаемых ресурсов.
/// </summary>
public record TrackedResourceListItem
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
    /// Дата и время последнего наблюдения.
    /// </summary>
    public DateTimeOffset? LastObservationAt { get; init; }
}

/// <summary>
/// Страница списка отслеживаемых ресурсов.
/// </summary>
public record ListTrackedResourcesResponse
{
    /// <summary>
    /// Элементы текущей страницы.
    /// </summary>
    public required IReadOnlyList<TrackedResourceListItem> Items { get; init; }

    /// <summary>
    /// Номер страницы, начиная с 1.
    /// </summary>
    public required int Page { get; init; }

    /// <summary>
    /// Размер страницы.
    /// </summary>
    public required int PageSize { get; init; }

    /// <summary>
    /// Общее количество ресурсов.
    /// </summary>
    public required int TotalCount { get; init; }
}

/// <summary>
/// Валидатор параметров пагинации.
/// </summary>
public class ListTrackedResourcesRequestValidator : AbstractValidator<ListTrackedResourcesRequest>
{
    public ListTrackedResourcesRequestValidator()
    {
        RuleFor(x => x.Page)
            .InclusiveBetween(1, int.MaxValue);

        RuleFor(x => x.PageSize)
            .InclusiveBetween(1, 100);
    }
}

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
            .Produces<ListTrackedResourcesResponse>(StatusCodes.Status200OK)
            .ProducesValidationProblem()
            .WithSummary("Список отслеживаемых ресурсов.")
            .WithDescription("Возвращает страницу списка отслеживаемых ресурсов текущего пользователя.");
    }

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
