using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace WebObserver.CoreApi.Feature.OpenApi;

/// <summary>
/// Добавляет схему безопасности Bearer в документ OpenAPI.
/// </summary>
public class BearerSecuritySchemeTransformer : IOpenApiDocumentTransformer
{
    public const string SchemeName = "Bearer";

    /// <summary>
    /// Добавляет схему безопасности Bearer в документ OpenAPI.
    /// </summary>
    /// <param name="document">Документ OpenAPI.</param>
    /// <param name="context">Контекст трансформации документа.</param>
    /// <param name="cancellationToken">Токен отмены.</param>
    /// <returns>Задача, представляющая асинхронную операцию.</returns>
    public Task TransformAsync(OpenApiDocument document, OpenApiDocumentTransformerContext context, CancellationToken cancellationToken)
    {
        document.Components ??= new OpenApiComponents();
        document.Components.SecuritySchemes ??= new Dictionary<string, IOpenApiSecurityScheme>();
        document.Components.SecuritySchemes[SchemeName] = new OpenApiSecurityScheme
        {
            Type = SecuritySchemeType.Http,
            Scheme = "bearer",
            BearerFormat = "JWT",
            In = ParameterLocation.Header,
            Description = "Введите JWT-токен в формате: Bearer {token}.",
        };

        return Task.CompletedTask;
    }
}
