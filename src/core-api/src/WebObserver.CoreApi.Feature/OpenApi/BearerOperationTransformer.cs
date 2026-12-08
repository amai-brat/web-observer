using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace WebObserver.CoreApi.Feature.OpenApi;

/// <summary>
/// Добавляет требование безопасности Bearer к операциям, требующим авторизации.
/// </summary>
public class BearerOperationTransformer : IOpenApiOperationTransformer
{
    /// <summary>
    /// Добавить требование безопасности Bearer к операции, если она требует авторизации.
    /// </summary>
    /// <param name="operation">Операция OpenAPI.</param>
    /// <param name="context">Контекст трансформации операции.</param>
    /// <param name="cancellationToken">Токен отмены.</param>
    /// <returns>Задача, представляющая асинхронную операцию.</returns>
    public Task TransformAsync(
        OpenApiOperation operation,
        OpenApiOperationTransformerContext context,
        CancellationToken cancellationToken)
    {
        var authorizeAttributes = context.Description.ActionDescriptor.EndpointMetadata.OfType<IAuthorizeData>();
        var allowAnonymous = context.Description.ActionDescriptor.EndpointMetadata.OfType<IAllowAnonymous>().Any();
        if (!authorizeAttributes.Any() || allowAnonymous)
        {
            return Task.CompletedTask;
        }

        operation.Security ??= new List<OpenApiSecurityRequirement>();
        operation.Security.Add(new OpenApiSecurityRequirement
        {
            [new OpenApiSecuritySchemeReference(BearerSecuritySchemeTransformer.SchemeName,
                hostDocument: context.Document)] = [],
        });

        return Task.CompletedTask;
    }
}
