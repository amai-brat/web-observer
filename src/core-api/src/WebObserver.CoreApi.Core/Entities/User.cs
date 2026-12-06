namespace WebObserver.CoreApi.Core.Entities;

/// <summary>
/// Пользователь системы.
/// </summary>
public class User
{
    public Guid Id { get; init; } = Guid.CreateVersion7();

    public required string Name { get; set; }

    public required string Email { get; set; }

    public required string Password { get; set; }
}
