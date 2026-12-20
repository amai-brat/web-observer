using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using WebObserver.CoreApi.Core.Abstractions.Repositories;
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
    public override string Tag => "Template";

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
    /// <param name="templates">Репозиторий чтения шаблонов.</param>
    /// <param name="cancellationToken">Токен отмены операции.</param>
    /// <returns>Список шаблонов отслеживания.</returns>
    private static async Task<IResult> HandleAsync(
        [FromServices] ITemplateReadRepository templates,
        CancellationToken cancellationToken)
    {
        var allTemplates = await templates.GetAllAsync(cancellationToken);

        var response = allTemplates
            .Select(t => new TemplateDto
            {
                Id = t.Id,
                Name = t.Name,
                Description = t.Description,
                SupportsStorage = t.SupportsStorage,
                Discriminator = t.Discriminator,
                Trigger = t.Trigger,
                TriggerDescription = t.TriggerDescription,
            })
            .ToList();

        return TypedResults.Ok(new GetTemplatesResponse { Templates = response });
    }
}
