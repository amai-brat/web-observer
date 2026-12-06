using System.Reflection;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace WebObserver.CoreApi.Feature.Abstractions;

public static class EndpointExtensions
{
    /// <summary>
    /// Регистрирует все наследники <see cref="EndpointBase"/> из сборки как синглтоны.
    /// </summary>
    /// <param name="services">Коллекция сервисов.</param>
    /// <param name="assembly">Сборка, содержащая endpoint'ы.</param>
    /// <returns>Коллекция сервисов.</returns>
    public static IServiceCollection AddEndpoints(this IServiceCollection services, Assembly assembly)
    {
        Type[] endpointTypes = assembly
            .GetTypes()
            .Where(t => t is { IsAbstract: false, IsClass: true } && t.IsSubclassOf(typeof(EndpointBase)))
            .ToArray();

        foreach (Type type in endpointTypes)
        {
            // AddSingleton, а не TryAddSingleton: несколько реализаций одного типа должны сосуществовать.
            services.AddSingleton(typeof(EndpointBase), type);
        }

        return services;
    }

    /// <summary>
    /// Регистрирует все endpoint'ы в группе <c>api/v1</c> с обязательной авторизацией.
    /// </summary>
    /// <param name="app">Построитель маршрутов.</param>
    /// <param name="services">Провайдер сервисов.</param>
    /// <returns>Построитель маршрутов.</returns>
    public static IEndpointRouteBuilder MapEndpoints(this IEndpointRouteBuilder app, IServiceProvider services)
    {
        RouteGroupBuilder group = app.MapGroup("api/v1").RequireAuthorization();
        foreach (EndpointBase endpoint in services.GetServices<EndpointBase>())
        {
            endpoint.MapEndpoint(group);
        }

        return app;
    }
}
