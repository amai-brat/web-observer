using FluentValidation;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using WebObserver.CoreApi.Core.Abstractions;
using WebObserver.CoreApi.Core.Entities;
using WebObserver.CoreApi.Feature.Abstractions;

namespace WebObserver.CoreApi.Feature.Auth;

/// <summary>
/// Запрос на вход пользователя.
/// </summary>
public record SignInRequest
{
    /// <summary>
    /// Адрес электронной почты.
    /// </summary>
    public required string Email { get; init; }

    /// <summary>
    /// Пароль в открытом виде.
    /// </summary>
    public required string Password { get; init; }
}

/// <summary>
/// Валидатор запроса на вход.
/// </summary>
public class SignInRequestValidator : AbstractValidator<SignInRequest>
{
    public SignInRequestValidator()
    {
        RuleFor(x => x.Email)
            .NotEmpty()
            .EmailAddress()
            .MaximumLength(320);

        RuleFor(x => x.Password)
            .NotEmpty()
            .MaximumLength(128);
    }
}

/// <summary>
/// Ответ на успешный вход.
/// </summary>
public record SignInResponse
{
    /// <summary>
    /// JWT access-токен.
    /// </summary>
    public required string AccessToken { get; init; }
}

/// <summary>
/// Вход пользователя и выпуск access-токена.
/// </summary>
public class SignInEndpoint : EndpointBase
{
    /// <inheritdoc />
    public override string Name => "SignIn";

    /// <inheritdoc />
    protected override RouteHandlerBuilder MapEndpointCore(IEndpointRouteBuilder app)
    {
        return app.MapPost("auth/signin", HandleAsync)
            .AllowAnonymous()
            .AddEndpointFilter<ValidationFilter<SignInRequest>>()
            .Accepts<SignInRequest>("application/json")
            .Produces<SignInResponse>(StatusCodes.Status200OK)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .WithSummary("Вход пользователя.")
            .WithDescription("Проверяет email и пароль и возвращает JWT access-токен.");
    }

    private static async Task<IResult> HandleAsync(
        [FromBody] SignInRequest request,
        [FromServices] IReadDbContext dbContext,
        [FromServices] IPasswordHasher passwordHasher,
        [FromServices] IJwtTokenGenerator tokenGenerator,
        CancellationToken cancellationToken)
    {
        User? user = await dbContext.Users
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.Email == request.Email, cancellationToken);
        if (user is null || !passwordHasher.Verify(request.Password, user.Password))
        {
            return TypedResults.Problem(
                statusCode: StatusCodes.Status401Unauthorized,
                title: "Неверные учётные данные.",
                detail: "Неверный email или пароль.");
        }

        string token = tokenGenerator.GenerateToken(user.Id, user.Name, user.Email);
        return TypedResults.Ok(new SignInResponse { AccessToken = token });
    }
}
