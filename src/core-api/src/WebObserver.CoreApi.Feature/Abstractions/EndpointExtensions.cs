using System.Reflection;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace WebObserver.CoreApi.Feature.Abstractions;

public static class EndpointExtensions
{
    /// <summary>
    /// Зарегистрировать все наследники <see cref="EndpointBase"/> из сборки как синглтоны.
    /// </summary>
    /// <param name="services">Коллекция сервисов.</param>
    /// <param name="assembly">Сборка, содержащая endpoint'ы.</param>
    /// <returns>Коллекция сервисов.</returns>
    public static IServiceCollection AddEndpoints(this IServiceCollection services, Assembly assembly)
    {
        var endpointTypes = assembly
            .GetTypes()
            .Where(t => t is { IsAbstract: false, IsClass: true } && t.IsSubclassOf(typeof(EndpointBase)))
            .ToArray();

        foreach (var type in endpointTypes)
        {
            services.AddSingleton(typeof(EndpointBase), type);
        }

        return services;
    }

    /// <summary>
    /// Зарегистрировать все endpoint'ы в группе <c>api/v1</c> с обязательной авторизацией.
    /// </summary>
    /// <param name="app">Построитель маршрутов.</param>
    /// <param name="services">Провайдер сервисов.</param>
    /// <returns>Построитель маршрутов.</returns>
    public static IEndpointRouteBuilder MapEndpoints(this IEndpointRouteBuilder app, IServiceProvider services)
    {
        var group = app.MapGroup("api/v1").RequireAuthorization();
        foreach (var endpoint in services.GetServices<EndpointBase>())
        {
            endpoint.MapEndpoint(group);
        }

        return app;
    }
}
