using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using WebObserver.CoreApi.Core.Abstractions;
using WebObserver.CoreApi.Core.Abstractions.Repositories;
using WebObserver.CoreApi.Feature.Abstractions;
using WebObserver.CoreApi.Feature.Scheduling;

namespace WebObserver.CoreApi.Feature.TrackedResources.Update;

/// <summary>
/// Обновляет cron-расписание отслеживаемого ресурса.
/// </summary>
public class UpdateTrackedResourceEndpoint : EndpointBase
{
    /// <inheritdoc />
    public override string Name => "UpdateTrackedResource";

    /// <inheritdoc />
    public override string Tag => "TrackedResource";
    
    /// <inheritdoc />
    protected override RouteHandlerBuilder MapEndpointCore(IEndpointRouteBuilder app)
    {
        return app.MapPatch("tracked-resources/{id:guid}", HandleAsync)
            .AddEndpointFilter<ValidationFilter<UpdateTrackedResourceRequest>>()
            .Accepts<UpdateTrackedResourceRequest>("application/json")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .WithSummary("Обновление расписания отслеживаемого ресурса.")
            .WithDescription("Обновляет cron-выражение расписания наблюдений отслеживаемого ресурса.");
    }

    /// <summary>
    /// Обновить cron-выражение расписания наблюдений отслеживаемого ресурса.
    /// </summary>
    /// <param name="id">Идентификатор отслеживаемого ресурса.</param>
    /// <param name="request">Запрос с новым cron-выражением.</param>
    /// <param name="trackedResources">Репозиторий записи отслеживаемых ресурсов.</param>
    /// <param name="currentUser">Текущий пользователь.</param>
    /// <param name="cancellationToken">Токен отмены операции.</param>
    /// <returns>Результат операции: 204 при успехе, 404 если ресурс не найден.</returns>
    private static async Task<IResult> HandleAsync(
        [FromRoute] Guid id,
        [FromBody] UpdateTrackedResourceRequest request,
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

        resource.CronExpression = request.CronExpression;
        resource.NextRunAt = CronSchedule.GetNextOccurrenceOrDefault(
            request.CronExpression,
            DateTimeOffset.UtcNow,
            resource.NextRunAt);
        await trackedResources.SaveChangesAsync(cancellationToken);

        return TypedResults.NoContent();
    }
}
