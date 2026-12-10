namespace WebObserver.CoreApi.Core.Entities;

/// <summary>
/// Пользователь системы.
/// </summary>
public class User
{
    /// <summary>
    /// Идентификатор пользователя.
    /// </summary>
    public Guid Id { get; init; } = Guid.CreateVersion7();

    /// <summary>
    /// Имя пользователя.
    /// </summary>
    public required string Name { get; set; }

    /// <summary>
    /// Электронная почта пользователя.
    /// </summary>
    public required string Email { get; set; }

    /// <summary>
    /// Хэш пароля пользователя.
    /// </summary>
    public required string Password { get; set; }
}
