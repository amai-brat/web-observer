using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using WebObserver.CoreApi.Core.Abstractions;
using WebObserver.CoreApi.Core.Abstractions.Repositories;
using WebObserver.CoreApi.Feature.Abstractions;

namespace WebObserver.CoreApi.Feature.Auth.SignIn;

/// <summary>
/// Вход пользователя и выпуск access-токена.
/// </summary>
public class SignInEndpoint : EndpointBase
{
    /// <inheritdoc />
    public override string Name => "SignIn";

    /// <inheritdoc />
    public override string Tag => "User";

    /// <inheritdoc />
    protected override RouteHandlerBuilder MapEndpointCore(IEndpointRouteBuilder app)
    {
        return app.MapPost("auth/signin", HandleAsync)
            .AllowAnonymous()
            .AddEndpointFilter<ValidationFilter<SignInRequest>>()
            .Accepts<SignInRequest>("application/json")
            .Produces<SignInResponse>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .WithSummary("Вход пользователя.")
            .WithDescription("Проверяет email и пароль и возвращает JWT access-токен.");
    }

    /// <summary>
    /// Проверить учётные данные и выпустить access-токен.
    /// </summary>
    /// <param name="request">Данные для входа.</param>
    /// <param name="users">Репозиторий чтения пользователей.</param>
    /// <param name="passwordHasher">Хешер паролей.</param>
    /// <param name="tokenGenerator">Генератор JWT-токенов.</param>
    /// <param name="cancellationToken">Токен отмены операции.</param>
    /// <returns>Результат операции: 200 с токеном при успехе, 401 при неверных данных.</returns>
    private static async Task<IResult> HandleAsync(
        [FromBody] SignInRequest request,
        [FromServices] IUserReadRepository users,
        [FromServices] IPasswordHasher passwordHasher,
        [FromServices] IJwtTokenGenerator tokenGenerator,
        CancellationToken cancellationToken)
    {
        var user = await users.GetByEmailAsync(request.Email, cancellationToken);
        if (user is null || !passwordHasher.Verify(request.Password, user.Password))
        {
            return TypedResults.Problem(
                statusCode: StatusCodes.Status401Unauthorized,
                title: "Неверные учётные данные.",
                detail: "Неверный email или пароль.");
        }

        var token = tokenGenerator.GenerateToken(user.Id, user.Name, user.Email);
        return TypedResults.Ok(new SignInResponse { AccessToken = token });
    }
}
