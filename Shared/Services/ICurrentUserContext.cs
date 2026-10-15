namespace Shared.Services;

using System.Security.Claims;

public interface ICurrentUserContext
{
    ClaimsPrincipal? User { get; }
    bool IsAuthenticated { get; }
    string? UserId { get; }
}
