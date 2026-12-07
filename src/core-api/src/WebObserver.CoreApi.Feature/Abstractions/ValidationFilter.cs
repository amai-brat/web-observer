using FluentValidation;
using Microsoft.AspNetCore.Http;

namespace WebObserver.CoreApi.Feature.Abstractions;

/// <summary>
/// Endpoint-фильтр, валидирующий аргумент запроса типа <typeparamref name="TRequest"/>.
/// </summary>
/// <typeparam name="TRequest">Тип запроса, подлежащего валидации.</typeparam>
public class ValidationFilter<TRequest>(IValidator<TRequest> validator) : IEndpointFilter
    where TRequest : class
{
    /// <summary>
    /// Валидировать аргумент запроса и передать управление следующему фильтру.
    /// </summary>
    /// <param name="context">Контекст вызова endpoint-фильтра.</param>
    /// <param name="next">Следующий фильтр в цепочке.</param>
    /// <returns>Результат обработки запроса.</returns>
    public async ValueTask<object?> InvokeAsync(
        EndpointFilterInvocationContext context,
        EndpointFilterDelegate next)
    {
        var request = context.Arguments.OfType<TRequest>().FirstOrDefault();
        if (request is null)
        {
            return await next(context);
        }

        var result = await validator.ValidateAsync(request, context.HttpContext.RequestAborted);
        if (result.IsValid)
        {
            return await next(context);
        }

        return TypedResults.ValidationProblem(result.ToDictionary());
    }
}
