using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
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
    /// Тэг endpoint'а.
    /// </summary>
    public abstract string Tag { get; }

    /// <summary>
    /// Зарегистрировать endpoint в маршрутизаторе и присвоить ему имя.
    /// </summary>
    /// <param name="app">Маршрутизатор приложения.</param>
    /// <returns>Построитель маршрута endpoint'а.</returns>
    public RouteHandlerBuilder MapEndpoint(IEndpointRouteBuilder app)
    {
        var builder = MapEndpointCore(app);
        builder.WithName(Name);
        builder.WithTags(Tag);
        return builder;
    }

    /// <summary>
    /// Определить маршрут, HTTP-метод и обработчик endpoint'а.
    /// </summary>
    /// <param name="app">Маршрутизатор приложения.</param>
    /// <returns>Построитель маршрута endpoint'а.</returns>
    protected abstract RouteHandlerBuilder MapEndpointCore(IEndpointRouteBuilder app);
}
