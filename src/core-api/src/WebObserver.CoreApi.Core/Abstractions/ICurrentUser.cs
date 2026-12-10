namespace WebObserver.CoreApi.Core.Abstractions;

/// <summary>
/// Доступ к данным текущего аутентифицированного пользователя.
/// </summary>
public interface ICurrentUser
{
    /// <summary>
    /// Идентификатор текущего пользователя.
    /// </summary>
    public Guid Id { get; }
}
