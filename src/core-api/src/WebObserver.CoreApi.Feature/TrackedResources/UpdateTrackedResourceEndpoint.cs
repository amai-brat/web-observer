using Cronos;
using FluentValidation;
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
/// Запрос обновления расписания отслеживаемого ресурса.
/// </summary>
public record UpdateTrackedResourceRequest
{
    /// <summary>
    /// Новое cron-выражение расписания наблюдений.
    /// </summary>
    public required string CronExpression { get; init; }
}

/// <summary>
/// Валидатор запроса обновления расписания.
/// </summary>
public class UpdateTrackedResourceRequestValidator : AbstractValidator<UpdateTrackedResourceRequest>
{
    public UpdateTrackedResourceRequestValidator()
    {
        RuleFor(x => x.CronExpression)
            .NotEmpty()
            .Must(expression =>
                CronExpression.TryParse(expression, CronFormat.Standard, out _) ||
                CronExpression.TryParse(expression, CronFormat.IncludeSeconds, out _))
            .WithMessage("Значение не является корректным cron-выражением.");
    }
}

/// <summary>
/// Обновляет cron-расписание отслеживаемого ресурса.
/// </summary>
public class UpdateTrackedResourceEndpoint : EndpointBase
{
    /// <inheritdoc />
    public override string Name => "UpdateTrackedResource";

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

    private static async Task<IResult> HandleAsync(
        [FromRoute] Guid id,
        [FromBody] UpdateTrackedResourceRequest request,
        [FromServices] IWriteDbContext dbContext,
        [FromServices] ICurrentUser currentUser,
        CancellationToken cancellationToken)
    {
        TrackedResource? resource = await dbContext.TrackedResources
            .FirstOrDefaultAsync(r => r.Id == id && r.UserId == currentUser.Id && !r.IsDeleted, cancellationToken);
        if (resource is null)
        {
            return TypedResults.Problem(
                statusCode: StatusCodes.Status404NotFound,
                title: "Ресурс не найден.",
                detail: $"Отслеживаемый ресурс с идентификатором {id} не найден.");
        }

        resource.CronExpression = request.CronExpression;
        await dbContext.SaveChangesAsync(cancellationToken);

        return TypedResults.NoContent();
    }
}
