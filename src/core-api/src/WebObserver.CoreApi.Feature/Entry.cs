using System.Reflection;
using FluentValidation;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.Extensions.DependencyInjection;
using WebObserver.CoreApi.Feature.Abstractions;
using WebObserver.CoreApi.Feature.OpenApi;

namespace WebObserver.CoreApi.Feature;

public static class Entry
{
    /// <summary>
    /// Регистрирует endpoint'ы, валидаторы и OpenAPI текущего слоя.
    /// </summary>
    public static IServiceCollection AddFeatures(this IServiceCollection services)
    {
        Assembly assembly = typeof(Entry).Assembly;

        services.AddValidatorsFromAssembly(assembly, includeInternalTypes: true);
        services.AddEndpoints(assembly);

        services.AddOpenApi(options =>
        {
            options.AddDocumentTransformer<BearerSecuritySchemeTransformer>();
            options.AddOperationTransformer<BearerOperationTransformer>();
        });

        return services;
    }
}
