namespace cdotweb.Infrastructure.Security;

using System;
using System.Reflection;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;

using Shared.Models;

public class EndpointPolicyFilter : IEndpointFilter
{
    private readonly string _policyName;

    // =========================================================================
    // THE MISSING CONSTRUCTOR: Explicitly maps the 1 string argument parameter
    // =========================================================================
    public EndpointPolicyFilter(string policyName)
    {
        _policyName = policyName ?? throw new ArgumentNullException(nameof(policyName));
    }

    // Runs on EVERY single incoming HTTP network call request
    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        var user = context.HttpContext.User;

        if (user?.Identity?.IsAuthenticated != true)
        {
            return Results.Unauthorized();
        }

        var authService = context.HttpContext.RequestServices.GetRequiredService<IAuthorizationService>();

        // Evaluates the string policy passed in through the constructor
        var authResult = await authService.AuthorizeAsync(user, _policyName);

        if (!authResult.Succeeded)
        {
            return Results.Forbid(); // Returns a clean HTTP 403 Forbidden
        }

        return await next(context);
    }

    // Runs ONLY ONCE during web host startup initialization
    public static EndpointFilterDelegate CreateFactory(EndpointFilterFactoryContext factoryContext, EndpointFilterDelegate next)
    {
        var attribute = factoryContext.MethodInfo.GetCustomAttribute<AuthorizePolicyAttribute>();

        if (attribute != null)
        {
            // Instantiates the filter by safely invoking your new 1-argument constructor
            var filter = new EndpointPolicyFilter(attribute.PolicyName);
            return invocationContext => filter.InvokeAsync(invocationContext, next);
        }

        // Fails Secure: Drop any unannotated routes inside this group into an automatic 403
        return async context =>
        {
            return Results.Forbid();
        };
    }
}
