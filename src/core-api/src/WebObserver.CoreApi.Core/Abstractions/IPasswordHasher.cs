namespace WebObserver.CoreApi.Core.Abstractions;

/// <summary>
/// Хэширование и проверка паролей.
/// </summary>
public interface IPasswordHasher
{
    /// <summary>
    /// Создаёт хэш пароля в формате {iterations}.{salt-base64}.{hash-base64}.
    /// </summary>
    public string Hash(string password);

    /// <summary>
    /// Проверяет, что пароль соответствует сохранённому хэшу.
    /// </summary>
    public bool Verify(string password, string hash);
}
