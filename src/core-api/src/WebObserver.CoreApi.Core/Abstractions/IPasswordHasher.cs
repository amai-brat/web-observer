namespace WebObserver.CoreApi.Core.Abstractions;

/// <summary>
/// Хэширование и проверка паролей.
/// </summary>
public interface IPasswordHasher
{
    /// <summary>
    /// Создать хэш пароля.
    /// </summary>
    /// <param name="password">Пароль для хэширования.</param>
    /// <returns>Хэш пароля.</returns>
    public string Hash(string password);

    /// <summary>
    /// Проверить соответствие пароля сохранённому хэшу.
    /// </summary>
    /// <param name="password">Пароль для проверки.</param>
    /// <param name="hash">Сохранённый хэш пароля.</param>
    /// <returns>Признак совпадения пароля с хэшем.</returns>
    public bool Verify(string password, string hash);
}
