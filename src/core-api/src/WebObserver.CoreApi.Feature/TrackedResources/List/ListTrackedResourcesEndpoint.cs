using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using WebObserver.CoreApi.Core.Abstractions;
using WebObserver.CoreApi.Core.Abstractions.Repositories;
using WebObserver.CoreApi.Feature.Abstractions;

namespace WebObserver.CoreApi.Feature.TrackedResources.List;

/// <summary>
/// Возвращает страницу списка отслеживаемых ресурсов текущего пользователя.
/// </summary>
public class ListTrackedResourcesEndpoint : EndpointBase
{
    /// <inheritdoc />
    public override string Name => "ListTrackedResources";

    /// <inheritdoc />
    public override string Tag => "TrackedResource";
    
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
    /// Вернуть страницу списка отслеживаемых ресурсов текущего пользователя.
    /// </summary>
    /// <param name="request">Параметры пагинации.</param>
    /// <param name="trackedResources">Репозиторий чтения отслеживаемых ресурсов.</param>
    /// <param name="currentUser">Текущий пользователь.</param>
    /// <param name="cancellationToken">Токен отмены операции.</param>
    /// <returns>Страница списка отслеживаемых ресурсов.</returns>
    private static async Task<IResult> HandleAsync(
        [AsParameters] ListTrackedResourcesRequest request,
        [FromServices] ITrackedResourceReadRepository trackedResources,
        [FromServices] ICurrentUser currentUser,
        CancellationToken cancellationToken)
    {
        var page = await trackedResources.GetPageAsync(currentUser.Id, request.Page, request.PageSize, cancellationToken);

        var items = page.Items
            .Select(r => new TrackedResourceListItem
            {
                Id = r.Id,
                TemplateId = r.TemplateId,
                CronExpression = r.CronExpression,
                StartedAt = r.StartedAt,
                EndedAt = r.EndedAt,
                LastChangeAt = r.LastChangeAt,
                LastObservationAt = r.LastObservationAt,
                NextRunAt = r.NextRunAt,
            })
            .ToList();

        return TypedResults.Ok(new ListTrackedResourcesResponse
        {
            Items = items,
            Page = request.Page,
            PageSize = request.PageSize,
            TotalCount = page.TotalCount,
        });
    }
}
