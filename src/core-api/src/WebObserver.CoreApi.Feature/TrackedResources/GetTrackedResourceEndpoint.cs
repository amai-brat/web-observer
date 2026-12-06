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
/// Возвращает отслеживаемый ресурс по идентификатору.
/// </summary>
public class GetTrackedResourceEndpoint : EndpointBase
{
    /// <inheritdoc />
    public override string Name => "GetTrackedResource";

    /// <inheritdoc />
    protected override RouteHandlerBuilder MapEndpointCore(IEndpointRouteBuilder app)
    {
        return app.MapGet("tracked-resources/{id:guid}", HandleAsync)
            .Produces<TrackedResourceResponse>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .WithSummary("Получение отслеживаемого ресурса.")
            .WithDescription("Возвращает отслеживаемый ресурс текущего пользователя по идентификатору.");
    }

    private static async Task<IResult> HandleAsync(
        [FromRoute] Guid id,
        [FromServices] IReadDbContext dbContext,
        [FromServices] ICurrentUser currentUser,
        CancellationToken cancellationToken)
    {
        TrackedResource? resource = await dbContext.TrackedResources
            .AsNoTracking()
            .FirstOrDefaultAsync(r => r.Id == id && r.UserId == currentUser.Id && !r.IsDeleted, cancellationToken);
        if (resource is null)
        {
            return TypedResults.Problem(
                statusCode: StatusCodes.Status404NotFound,
                title: "Ресурс не найден.",
                detail: $"Отслеживаемый ресурс с идентификатором {id} не найден.");
        }

        return TypedResults.Ok(resource.ToResponse());
    }
}
