namespace WebObserver.CoreApi.Feature.Auth.SignIn;

/// <summary>
/// Ответ на вход пользователя.
/// </summary>
public class SignInResponse
{
    /// <summary>
    /// JWT access-токен.
    /// </summary>
    public string AccessToken { get; set; } = string.Empty;
}
