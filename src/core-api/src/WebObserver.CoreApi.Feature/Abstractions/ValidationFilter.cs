using FluentValidation;
using Microsoft.AspNetCore.Http;

namespace WebObserver.CoreApi.Feature.Abstractions;

/// <summary>
/// Endpoint-фильтр, валидирующий аргумент запроса типа <typeparamref name="TRequest"/>.
/// </summary>
/// <typeparam name="TRequest">Тип запроса, подлежащего валидации.</typeparam>
public class ValidationFilter<TRequest> : IEndpointFilter
    where TRequest : class
{
    private readonly IValidator<TRequest> _validator;

    public ValidationFilter(IValidator<TRequest> validator)
    {
        _validator = validator;
    }

    /// <inheritdoc />
    public async ValueTask<object?> InvokeAsync(
        EndpointFilterInvocationContext context,
        EndpointFilterDelegate next)
    {
        TRequest? request = context.Arguments.OfType<TRequest>().FirstOrDefault();
        if (request is null)
        {
            return await next(context);
        }

        FluentValidation.Results.ValidationResult result = await _validator.ValidateAsync(request, context.HttpContext.RequestAborted);
        if (result.IsValid)
        {
            return await next(context);
        }

        return TypedResults.ValidationProblem(result.ToDictionary());
    }
}
