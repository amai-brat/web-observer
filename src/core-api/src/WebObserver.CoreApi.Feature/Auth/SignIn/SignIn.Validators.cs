using FluentValidation;

namespace WebObserver.CoreApi.Feature.Auth.SignIn;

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
