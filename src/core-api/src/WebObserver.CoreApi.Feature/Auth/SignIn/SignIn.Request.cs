namespace WebObserver.CoreApi.Feature.Auth.SignIn;

/// <summary>
/// Запрос на вход пользователя.
/// </summary>
public class SignInRequest
{
    /// <summary>
    /// Email пользователя.
    /// </summary>
    public string Email { get; set; } = string.Empty;

    /// <summary>
    /// Пароль пользователя.
    /// </summary>
    public string Password { get; set; } = string.Empty;
}
