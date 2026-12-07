using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using WebObserver.CoreApi.Core.Abstractions;
using WebObserver.CoreApi.Core.Abstractions.Repositories;
using WebObserver.CoreApi.Feature.Abstractions;

namespace WebObserver.CoreApi.Feature.Observations.GetDiff;

/// <summary>
/// Возвращает diff наблюдения с предыдущим наблюдением.
/// </summary>
public class GetDiffEndpoint : EndpointBase
{
    /// <inheritdoc />
    public override string Name => "GetDiff";

    /// <inheritdoc />
    protected override RouteHandlerBuilder MapEndpointCore(IEndpointRouteBuilder app)
    {
        return app.MapGet("tracked-resources/{id:guid}/observations/{observationId:guid}/diff", HandleAsync)
            .Produces<GetDiffResponse>()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .WithSummary("Diff наблюдения.")
            .WithDescription("Возвращает diff наблюдения с предыдущим наблюдением отслеживаемого ресурса.");
    }

    /// <summary>
    /// Возвращает diff наблюдения с предыдущим наблюдением.
    /// </summary>
    /// <param name="id">Идентификатор отслеживаемого ресурса.</param>
    /// <param name="observationId">Идентификатор наблюдения.</param>
    /// <param name="trackedResources">Репозиторий чтения отслеживаемых ресурсов.</param>
    /// <param name="observations">Репозиторий чтения наблюдений.</param>
    /// <param name="diffs">Репозиторий чтения diff.</param>
    /// <param name="currentUser">Текущий пользователь.</param>
    /// <param name="cancellationToken">Токен отмены.</param>
    /// <returns>Diff наблюдения.</returns>
    private static async Task<IResult> HandleAsync(
        [FromRoute] Guid id,
        [FromRoute] Guid observationId,
        [FromServices] ITrackedResourceReadRepository trackedResources,
        [FromServices] IObservationReadRepository observations,
        [FromServices] IDiffReadRepository diffs,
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

        var observationExists = await observations.ExistsForTrackedResourceAsync(observationId, id, cancellationToken);
        if (!observationExists)
        {
            return TypedResults.Problem(
                statusCode: StatusCodes.Status404NotFound,
                title: "Наблюдение не найдено.",
                detail: $"Наблюдение с идентификатором {observationId} не найдено.");
        }

        var diff = await diffs.GetByObservationAsync(observationId, cancellationToken);
        if (diff is null)
        {
            return TypedResults.Problem(
                statusCode: StatusCodes.Status404NotFound,
                title: "Diff не найден.",
                detail: $"Diff для наблюдения с идентификатором {observationId} не найден.");
        }

        return TypedResults.Ok(new GetDiffResponse
        {
            ObservationId = observationId,
            FirstObservationId = diff.FirstObservationId,
            Payload = diff.Payload,
        });
    }
}
