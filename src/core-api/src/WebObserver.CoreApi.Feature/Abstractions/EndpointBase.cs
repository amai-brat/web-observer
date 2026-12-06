using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;

namespace WebObserver.CoreApi.Feature.Abstractions;

/// <summary>
/// Базовый класс вертикального среза: описывает один endpoint.
/// </summary>
public abstract class EndpointBase
{
    /// <summary>
    /// Уникальное имя endpoint'а, используемое для генерации ссылок.
    /// </summary>
    public abstract string Name { get; }

    /// <summary>
    /// Регистрирует endpoint в маршрутизаторе и присваивает ему имя.
    /// </summary>
    public RouteHandlerBuilder MapEndpoint(IEndpointRouteBuilder app)
    {
        RouteHandlerBuilder builder = MapEndpointCore(app);
        builder.WithName(Name);
        return builder;
    }

    /// <summary>
    /// Определяет маршрут, HTTP-метод и обработчик endpoint'а.
    /// </summary>
    protected abstract RouteHandlerBuilder MapEndpointCore(IEndpointRouteBuilder app);
}
