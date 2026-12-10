namespace WebObserver.CoreApi.Feature.Auth.SignUp;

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
