using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using WebObserver.CoreApi.Core.Abstractions;
using WebObserver.CoreApi.Core.Entities;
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
    /// <param name="dbContext">Контекст чтения базы данных.</param>
    /// <param name="currentUser">Текущий пользователь.</param>
    /// <param name="cancellationToken">Токен отмены.</param>
    /// <returns>Diff наблюдения.</returns>
    private static async Task<IResult> HandleAsync(
        [FromRoute] Guid id,
        [FromRoute] Guid observationId,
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

        bool observationExists = await dbContext.Observations
            .AsNoTracking()
            .AnyAsync(o => o.Id == observationId && o.TrackedResourceId == id, cancellationToken);
        if (!observationExists)
        {
            return TypedResults.Problem(
                statusCode: StatusCodes.Status404NotFound,
                title: "Наблюдение не найдено.",
                detail: $"Наблюдение с идентификатором {observationId} не найдено.");
        }

        Diff? diff = await dbContext.Diffs
            .AsNoTracking()
            .FirstOrDefaultAsync(d => d.SecondObservationId == observationId, cancellationToken);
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
