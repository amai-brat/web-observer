using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using WebObserver.CoreApi.Core.Abstractions;
using WebObserver.CoreApi.Core.Abstractions.Repositories;
using WebObserver.CoreApi.Feature.Abstractions;

namespace WebObserver.CoreApi.Feature.TrackedResources.Delete;

/// <summary>
/// Удаляет отслеживаемый ресурс (мягкое удаление).
/// </summary>
public class DeleteTrackedResourceEndpoint : EndpointBase
{
    /// <inheritdoc />
    public override string Name => "DeleteTrackedResource";

    /// <inheritdoc />
    public override string Tag => "TrackedResource";
    
    /// <inheritdoc />
    protected override RouteHandlerBuilder MapEndpointCore(IEndpointRouteBuilder app)
    {
        return app.MapDelete("tracked-resources/{id:guid}", HandleAsync)
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .WithSummary("Удаление отслеживаемого ресурса.")
            .WithDescription("Выполняет мягкое удаление отслеживаемого ресурса: помечает его как удалённый и фиксирует дату завершения отслеживания.");
    }

    /// <summary>
    /// Выполнить мягкое удаление отслеживаемого ресурса текущего пользователя.
    /// </summary>
    /// <param name="id">Идентификатор отслеживаемого ресурса.</param>
    /// <param name="trackedResources">Репозиторий записи отслеживаемых ресурсов.</param>
    /// <param name="currentUser">Текущий пользователь.</param>
    /// <param name="cancellationToken">Токен отмены операции.</param>
    /// <returns>Результат операции: 204 при успехе, 404 если ресурс не найден.</returns>
    private static async Task<IResult> HandleAsync(
        [FromRoute] Guid id,
        [FromServices] ITrackedResourceWriteRepository trackedResources,
        [FromServices] ICurrentUser currentUser,
        CancellationToken cancellationToken)
    {
        var resource = await trackedResources.GetOwnedAsync(id, currentUser.Id, cancellationToken);
        if (resource is null)
        {
            return TypedResults.Problem(
                statusCode: StatusCodes.Status404NotFound,
                title: "Ресурс не найден.",
                detail: $"Отслеживаемый ресурс с идентификатором {id} не найден.");
        }

        resource.IsDeleted = true;
        resource.EndedAt = DateTimeOffset.UtcNow;
        await trackedResources.SaveChangesAsync(cancellationToken);

        return TypedResults.NoContent();
    }
}
