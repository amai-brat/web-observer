using System.Security.Claims;
using WebObserver.CoreApi.Core.Abstractions;

namespace WebObserver.CoreApi.Web;

/// <summary>
/// Предоставляет идентификатор текущего аутентифицированного пользователя.
/// </summary>
public class CurrentUser(IHttpContextAccessor accessor) : ICurrentUser
{
    /// <inheritdoc />
    public Guid Id
    {
        get
        {
            var value = accessor.HttpContext?.User.FindFirstValue(ClaimTypes.NameIdentifier)
                        ?? accessor.HttpContext?.User.FindFirstValue("sub");
            return Guid.TryParse(value, out var id) ? id : Guid.Empty;
        }
    }
}
