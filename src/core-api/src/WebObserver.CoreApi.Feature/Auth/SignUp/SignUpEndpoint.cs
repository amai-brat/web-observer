using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using WebObserver.CoreApi.Core.Abstractions;
using WebObserver.CoreApi.Core.Abstractions.Repositories;
using WebObserver.CoreApi.Core.Entities;
using WebObserver.CoreApi.Feature.Abstractions;

namespace WebObserver.CoreApi.Feature.Auth.SignUp;

/// <summary>
/// Регистрация нового пользователя.
/// </summary>
public class SignUpEndpoint : EndpointBase
{
    /// <inheritdoc />
    public override string Name => "SignUp";

    /// <inheritdoc />
    public override string Tag => "User";
    
    /// <inheritdoc />
    protected override RouteHandlerBuilder MapEndpointCore(IEndpointRouteBuilder app)
    {
        return app.MapPost("auth/signup", HandleAsync)
            .AllowAnonymous()
            .AddEndpointFilter<ValidationFilter<SignUpRequest>>()
            .Accepts<SignUpRequest>("application/json")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status409Conflict)
            .WithSummary("Регистрация нового пользователя.")
            .WithDescription("Создаёт пользователя с указанными именем, email и паролем. Email должен быть уникальным.");
    }

    /// <summary>
    /// Создать пользователя с указанными данными.
    /// </summary>
    /// <param name="request">Данные для регистрации.</param>
    /// <param name="users">Репозиторий записи пользователей.</param>
    /// <param name="passwordHasher">Хешер паролей.</param>
    /// <param name="cancellationToken">Токен отмены операции.</param>
    /// <returns>Результат операции: 204 при успехе, 409 при существующем email.</returns>
    private static async Task<IResult> HandleAsync(
        [FromBody] SignUpRequest request,
        [FromServices] IUserWriteRepository users,
        [FromServices] IPasswordHasher passwordHasher,
        CancellationToken cancellationToken)
    {
        var emailExists = await users.ExistsByEmailAsync(request.Email, cancellationToken);
        if (emailExists)
        {
            return TypedResults.Problem(
                statusCode: StatusCodes.Status409Conflict,
                title: "Пользователь уже существует.",
                detail: "Пользователь с указанным email уже зарегистрирован.");
        }

        var user = new User
        {
            Name = request.Name,
            Email = request.Email,
            Password = passwordHasher.Hash(request.Password),
        };

        await users.AddAsync(user, cancellationToken);
        await users.SaveChangesAsync(cancellationToken);
        return TypedResults.NoContent();
    }
}
