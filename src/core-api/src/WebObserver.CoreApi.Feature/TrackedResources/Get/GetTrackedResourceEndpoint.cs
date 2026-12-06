using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using WebObserver.CoreApi.Core.Abstractions;
using WebObserver.CoreApi.Feature.Abstractions;
using WebObserver.CoreApi.Core.Entities;

namespace WebObserver.CoreApi.Feature.TrackedResources.Get;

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
            .Produces<TrackedResourceResponse>()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .WithSummary("Получение отслеживаемого ресурса.")
            .WithDescription("Возвращает отслеживаемый ресурс текущего пользователя по идентификатору.");
    }

    /// <summary>
    /// Возвращает отслеживаемый ресурс текущего пользователя по идентификатору.
    /// </summary>
    /// <param name="id">Идентификатор отслеживаемого ресурса.</param>
    /// <param name="dbContext">Контекст чтения из базы данных.</param>
    /// <param name="currentUser">Текущий пользователь.</param>
    /// <param name="cancellationToken">Токен отмены операции.</param>
    /// <returns>Результат операции: 200 с данными ресурса, 404 если ресурс не найден.</returns>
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
