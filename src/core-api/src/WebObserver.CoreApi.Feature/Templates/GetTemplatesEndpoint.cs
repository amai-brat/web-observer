using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using WebObserver.CoreApi.Core.Abstractions;
using WebObserver.CoreApi.Feature.Abstractions;

namespace WebObserver.CoreApi.Feature.Templates;

/// <summary>
/// Шаблон отслеживания в ответе.
/// </summary>
public record TemplateResponse
{
    /// <summary>
    /// Идентификатор шаблона.
    /// </summary>
    public required int Id { get; init; }

    /// <summary>
    /// Название шаблона.
    /// </summary>
    public required string Name { get; init; }

    /// <summary>
    /// Описание шаблона.
    /// </summary>
    public required string Description { get; init; }

    /// <summary>
    /// Поддерживает ли шаблон сохранение содержимого в S3.
    /// </summary>
    public required bool SupportsStorage { get; init; }

    /// <summary>
    /// Дискриминатор типа отслеживаемого ресурса, создаваемого по шаблону.
    /// </summary>
    public required string Discriminator { get; init; }
}

/// <summary>
/// Список шаблонов отслеживания.
/// </summary>
public record GetTemplatesResponse
{
    /// <summary>
    /// Доступные шаблоны.
    /// </summary>
    public required IReadOnlyList<TemplateResponse> Templates { get; init; }
}

/// <summary>
/// Возвращает список доступных шаблонов отслеживания.
/// </summary>
public class GetTemplatesEndpoint : EndpointBase
{
    /// <inheritdoc />
    public override string Name => "GetTemplates";

    /// <inheritdoc />
    protected override RouteHandlerBuilder MapEndpointCore(IEndpointRouteBuilder app)
    {
        return app.MapGet("templates", HandleAsync)
            .Produces<GetTemplatesResponse>(StatusCodes.Status200OK)
            .WithSummary("Список шаблонов отслеживания.")
            .WithDescription("Возвращает все доступные шаблоны отслеживания.");
    }

    private static async Task<IResult> HandleAsync(
        [FromServices] IReadDbContext dbContext,
        CancellationToken cancellationToken)
    {
        List<TemplateResponse> templates = await dbContext.Templates
            .AsNoTracking()
            .OrderBy(t => t.Id)
            .Select(t => new TemplateResponse
            {
                Id = t.Id,
                Name = t.Name,
                Description = t.Description,
                SupportsStorage = t.SupportsStorage,
                Discriminator = t.Discriminator,
            })
            .ToListAsync(cancellationToken);

        return TypedResults.Ok(new GetTemplatesResponse { Templates = templates });
    }
}
