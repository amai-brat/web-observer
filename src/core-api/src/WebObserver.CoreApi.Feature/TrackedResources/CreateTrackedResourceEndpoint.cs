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
/// Валидатор запроса создания отслеживаемого ресурса.
/// </summary>
public class CreateTrackedResourceRequestValidator : AbstractValidator<CreateTrackedResourceRequest>
{
    public CreateTrackedResourceRequestValidator()
    {
        RuleFor(x => x.TemplateId)
            .GreaterThan(0);

        RuleFor(x => x.CronExpression)
            .NotEmpty()
            .Must(expression =>
                CronExpression.TryParse(expression, CronFormat.Standard, out _) ||
                CronExpression.TryParse(expression, CronFormat.IncludeSeconds, out _))
            .WithMessage("Значение не является корректным cron-выражением.");

        RuleFor(x => ((CreateFileTrackedResourceRequest)x).FileUrl)
            .NotEmpty()
            .MaximumLength(2048)
            .When(x => x is CreateFileTrackedResourceRequest);
    }
}

/// <summary>
/// Создаёт новое отслеживаемое ресурс по шаблону.
/// </summary>
public class CreateTrackedResourceEndpoint : EndpointBase
{
    /// <inheritdoc />
    public override string Name => "CreateTrackedResource";

    /// <inheritdoc />
    protected override RouteHandlerBuilder MapEndpointCore(IEndpointRouteBuilder app)
    {
        return app.MapPost("tracked-resources", HandleAsync)
            .AddEndpointFilter<ValidationFilter<CreateTrackedResourceRequest>>()
            .Accepts<CreateTrackedResourceRequest>("application/json")
            .Produces<CreateTrackedResourceResponse>(StatusCodes.Status201Created)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .WithSummary("Создание отслеживаемого ресурса.")
            .WithDescription("Создаёт отслеживаемый ресурс по шаблону и возвращает его идентификатор.");
    }

    private static async Task<IResult> HandleAsync(
        [FromBody] CreateTrackedResourceRequest request,
        [FromServices] IWriteDbContext dbContext,
        [FromServices] ICurrentUser currentUser,
        CancellationToken cancellationToken)
    {
        Template? template = await dbContext.Templates
            .AsNoTracking()
            .FirstOrDefaultAsync(t => t.Id == request.TemplateId, cancellationToken);
        if (template is null)
        {
            return TypedResults.Problem(
                statusCode: StatusCodes.Status404NotFound,
                title: "Шаблон не найден.",
                detail: $"Шаблон с идентификатором {request.TemplateId} не существует.");
        }

        if (request is CreateFileTrackedResourceRequest fileRequest && template.Discriminator != "file")
        {
            return TypedResults.Problem(
                statusCode: StatusCodes.Status400BadRequest,
                title: "Несоответствие типа ресурса и шаблона.",
                detail: $"Шаблон {template.Id} не предназначен для отслеживания файлов.");
        }

        TrackedResource resource = request switch
        {
            CreateFileTrackedResourceRequest file => new FileTrackedResource
            {
                UserId = currentUser.Id,
                TemplateId = template.Id,
                CronExpression = file.CronExpression,
                SaveToStorage = file.SaveToStorage,
                FileUrl = file.FileUrl,
            },
            _ => throw new NotSupportedException($"Тип запроса '{request.GetType().Name}' не поддерживается."),
        };

        dbContext.TrackedResources.Add(resource);
        await dbContext.SaveChangesAsync(cancellationToken);

        return TypedResults.Created($"/api/v1/tracked-resources/{resource.Id}", new CreateTrackedResourceResponse { Id = resource.Id });
    }
}
