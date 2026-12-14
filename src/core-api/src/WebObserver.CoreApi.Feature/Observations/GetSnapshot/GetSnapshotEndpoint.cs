using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Logging;
using WebObserver.CoreApi.Core.Abstractions;
using WebObserver.CoreApi.Core.Abstractions.Repositories;
using WebObserver.CoreApi.Feature.Abstractions;

namespace WebObserver.CoreApi.Feature.Observations.GetSnapshot;

/// <summary>
/// Возвращает снимок наблюдения.
/// </summary>
public class GetSnapshotEndpoint : EndpointBase
{
    /// <inheritdoc />
    public override string Name => "GetSnapshot";
    
    /// <inheritdoc />
    public override string Tag => "Observation";

    /// <inheritdoc />
    protected override RouteHandlerBuilder MapEndpointCore(IEndpointRouteBuilder app)
    {
        return app.MapGet("tracked-resources/{id:guid}/observations/{observationId:guid}/snapshot", HandleAsync)
            .Produces<GetSnapshotResponse>()
            .Produces(StatusCodes.Status200OK, contentType: "application/octet-stream")
            .ProducesProblem(StatusCodes.Status404NotFound)
            .WithSummary("Снимок наблюдения.")
            .WithDescription("Возвращает снимок наблюдения: JSON с метаданными и содержимым в base64, если размер не превышает 64 КБ, иначе файл с содержимым.");
    }

    /// <summary>
    /// Вернуть снимок наблюдения.
    /// </summary>
    /// <param name="id">Идентификатор отслеживаемого ресурса.</param>
    /// <param name="observationId">Идентификатор наблюдения.</param>
    /// <param name="trackedResources">Репозиторий чтения отслеживаемых ресурсов.</param>
    /// <param name="snapshots">Репозиторий чтения снимков.</param>
    /// <param name="storage">Хранилище S3.</param>
    /// <param name="currentUser">Текущий пользователь.</param>
    /// <param name="logger">Логгер.</param>
    /// <param name="cancellationToken">Токен отмены.</param>
    /// <returns>Снимок наблюдения в виде JSON или файла.</returns>
    private static async Task<IResult> HandleAsync(
        [FromRoute] Guid id,
        [FromRoute] Guid observationId,
        [FromServices] ITrackedResourceReadRepository trackedResources,
        [FromServices] ISnapshotReadRepository snapshots,
        [FromServices] IS3Storage storage,
        [FromServices] ICurrentUser currentUser,
        [FromServices] ILogger<GetSnapshotEndpoint> logger,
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

        var snapshot = await snapshots.GetForObservationAsync(observationId, id, cancellationToken);
        if (snapshot is null)
        {
            return TypedResults.Problem(
                statusCode: StatusCodes.Status404NotFound,
                title: "Снимок не найден.",
                detail: $"Снимок для наблюдения с идентификатором {observationId} не найден.");
        }

        var response = await snapshot.ToResponse(storage, logger);
        return TypedResults.Ok(response);
    }
}
