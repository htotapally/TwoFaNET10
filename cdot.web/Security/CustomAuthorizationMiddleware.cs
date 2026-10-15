using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;

namespace cdotweb.Security;

public class CustomAuthorizationMiddleware(
    RequestDelegate next,
    AuthorizationMappingService mappingService,
    IAuthorizationService authorizationService)
{
    private readonly RequestDelegate _next = next;
    private readonly AuthorizationMappingService _mappingService = mappingService;
    private readonly IAuthorizationService _authorizationService = authorizationService;

    public async Task InvokeAsync(HttpContext context)
    {
        // 1. Grab the active browser request URL path
        var currentPath = context.Request.Path.Value ?? "/";

        // 2. Look up if this route has a policy attached inside navigationmenu.json
        var requiredPolicy = _mappingService.GetRequiredPolicyForRoute(currentPath);

        if (!string.IsNullOrEmpty(requiredPolicy))
        {
            // 🔴 PLACE BREAKPOINT 1 HERE: To watch the request get caught by the filter
            var user = context.User;

            if (user.Identity?.IsAuthenticated == false)
            {
                // Challenge the user to log in if anonymous
                await context.ChallengeAsync();
                return;
            }

            // 3. Evaluate the active policy rules dynamically
            var authResult = await _authorizationService.AuthorizeAsync(user, requiredPolicy);

            if (!authResult.Succeeded)
            {
                // 🔴 PLACE BREAKPOINT 2 HERE: To watch unauthorized requests get blocked
                context.Response.Redirect("/Account/AccessDenied?ReturnUrl=" + System.Uri.EscapeDataString(currentPath));
                return;
            }
        }

        // 4. Everything matches beautifully, pass control to the page layout engine
        await _next(context);
    }
}
