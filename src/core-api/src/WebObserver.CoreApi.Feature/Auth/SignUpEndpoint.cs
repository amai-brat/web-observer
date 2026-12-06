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
/// Запрос на регистрацию пользователя.
/// </summary>
public record SignUpRequest
{
    /// <summary>
    /// Отображаемое имя пользователя.
    /// </summary>
    public required string Name { get; init; }

    /// <summary>
    /// Адрес электронной почты, используемый для входа.
    /// </summary>
    public required string Email { get; init; }

    /// <summary>
    /// Пароль в открытом виде.
    /// </summary>
    public required string Password { get; init; }
}

/// <summary>
/// Валидатор запроса на регистрацию.
/// </summary>
public class SignUpRequestValidator : AbstractValidator<SignUpRequest>
{
    public SignUpRequestValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty()
            .MaximumLength(256);

        RuleFor(x => x.Email)
            .NotEmpty()
            .EmailAddress()
            .MaximumLength(320);

        RuleFor(x => x.Password)
            .NotEmpty()
            .MinimumLength(8)
            .MaximumLength(128);
    }
}

/// <summary>
/// Регистрация нового пользователя.
/// </summary>
public class SignUpEndpoint : EndpointBase
{
    /// <inheritdoc />
    public override string Name => "SignUp";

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

    private static async Task<IResult> HandleAsync(
        [FromBody] SignUpRequest request,
        [FromServices] IWriteDbContext dbContext,
        [FromServices] IPasswordHasher passwordHasher,
        CancellationToken cancellationToken)
    {
        bool emailExists = await dbContext.Users
            .AnyAsync(u => u.Email == request.Email, cancellationToken);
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

        dbContext.Users.Add(user);
        await dbContext.SaveChangesAsync(cancellationToken);
        return TypedResults.NoContent();
    }
}
