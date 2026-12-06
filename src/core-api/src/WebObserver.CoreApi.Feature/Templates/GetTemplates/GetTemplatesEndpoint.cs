using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using WebObserver.CoreApi.Core.Abstractions;
using WebObserver.CoreApi.Feature.Abstractions;

namespace WebObserver.CoreApi.Feature.Templates.GetTemplates;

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
            .Produces<GetTemplatesResponse>()
            .WithSummary("Список шаблонов отслеживания.")
            .WithDescription("Возвращает все доступные шаблоны отслеживания.");
    }

    /// <summary>
    /// Получить список шаблонов отслеживания.
    /// </summary>
    /// <param name="dbContext">Контекст чтения базы данных.</param>
    /// <param name="cancellationToken">Токен отмены операции.</param>
    /// <returns>Список шаблонов отслеживания.</returns>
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
