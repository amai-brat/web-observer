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
/// Ответ с diff наблюдения.
/// </summary>
public record GetDiffResponse
{
    /// <summary>
    /// Идентификатор наблюдения, для которого возвращается diff.
    /// </summary>
    public required Guid ObservationId { get; init; }

    /// <summary>
    /// Идентификатор предыдущего наблюдения.
    /// </summary>
    public required Guid FirstObservationId { get; init; }

    /// <summary>
    /// Полезная нагрузка diff.
    /// </summary>
    public required DiffPayload Payload { get; init; }
}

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
            .Produces<GetDiffResponse>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .WithSummary("Diff наблюдения.")
            .WithDescription("Возвращает diff наблюдения с предыдущим наблюдением отслеживаемого ресурса.");
    }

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
