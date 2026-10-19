namespace cdotweb.Security;

using System.Security.Claims;

using Microsoft.AspNetCore.Http;

using Shared.Services.Api;

public class CurrentUserContext : ICurrentUserContext
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public CurrentUserContext(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    public ClaimsPrincipal? User => _httpContextAccessor.HttpContext?.User;
    public bool IsAuthenticated => User?.Identity?.IsAuthenticated ?? false;
    public string? UserId => User?.FindFirst(ClaimTypes.NameIdentifier)?.Value;
}
