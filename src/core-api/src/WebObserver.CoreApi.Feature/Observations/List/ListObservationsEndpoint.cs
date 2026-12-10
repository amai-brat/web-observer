using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using WebObserver.CoreApi.Core.Abstractions;
using WebObserver.CoreApi.Core.Abstractions.Repositories;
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
    public override string Tag => "Observation";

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
    /// Вернуть страницу списка наблюдений отслеживаемого ресурса.
    /// </summary>
    /// <param name="id">Идентификатор отслеживаемого ресурса.</param>
    /// <param name="request">Параметры пагинации.</param>
    /// <param name="trackedResources">Репозиторий чтения отслеживаемых ресурсов.</param>
    /// <param name="observations">Репозиторий чтения наблюдений.</param>
    /// <param name="currentUser">Текущий пользователь.</param>
    /// <param name="cancellationToken">Токен отмены.</param>
    /// <returns>Страница списка наблюдений.</returns>
    private static async Task<IResult> HandleAsync(
        [FromRoute] Guid id,
        [AsParameters] ListObservationsRequest request,
        [FromServices] ITrackedResourceReadRepository trackedResources,
        [FromServices] IObservationReadRepository observations,
        [FromServices] ICurrentUser currentUser,
        CancellationToken cancellationToken)
    {
        var resourceExists = await trackedResources.ExistsOwnedAsync(id, currentUser.Id, cancellationToken);
        if (!resourceExists)
        {
            return TypedResults.Problem(
                statusCode: StatusCodes.Status404NotFound,
                title: "Ресурс не найден.",
                detail: $"Отслеживаемый ресурс с идентификатором {id} не найден.");
        }

        var page = await observations.GetPageForTrackedResourceAsync(id, request.Page, request.PageSize, cancellationToken);

        var items = page.Items
            .Select(o => new ObservationListItem
            {
                Id = o.Id,
                OccuredAt = o.OccuredAt,
                SnapshotSummary = o.SnapshotSummary,
                DiffSummary = o.DiffSummary,
            })
            .ToList();

        return TypedResults.Ok(new ListObservationsResponse
        {
            Items = items,
            Page = request.Page,
            PageSize = request.PageSize,
            TotalCount = page.TotalCount,
        });
    }
}
