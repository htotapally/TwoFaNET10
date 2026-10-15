namespace cdotapp;

using System;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;

using MediatR;

using Microsoft.AspNetCore.Authorization; // Interface: IAuthorizationService lives here

using Shared.Models;                     // Access to AuthorizePolicyAttribute
using Shared.Services;                   // Interface: ICurrentUserContext lives here

public class AuthorizationBehavior<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
    where TRequest : IRequest<TResponse>
{
    private readonly ICurrentUserContext _userContext;
    private readonly IAuthorizationService _authorizationService;

    public AuthorizationBehavior(
        ICurrentUserContext userContext,
        IAuthorizationService authorizationService)
    {
        _userContext = userContext;
        _authorizationService = authorizationService;
    }

    public async Task<TResponse> Handle(
        TRequest request,
        RequestHandlerDelegate<TResponse> next,
        CancellationToken cancellationToken)
    {
        // 1. Scan for custom security attributes on the command/query class
        var policyAttributes = typeof(TRequest).GetCustomAttributes<AuthorizePolicyAttribute>();

        if (policyAttributes.Any())
        {
            // 2. Fail early if user identity context is completely missing
            if (!_userContext.IsAuthenticated || _userContext.User == null)
            {
                throw new UnauthorizedAccessException("User is unauthenticated.");
            }

            // 3. Evaluate each policy found against the user's claims principal
            foreach (var attribute in policyAttributes)
            {
                var result = await _authorizationService.AuthorizeAsync(_userContext.User, attribute.PolicyName);

                if (!result.Succeeded)
                {
                    throw new UnauthorizedAccessException($"Authorization failed for policy: {attribute.PolicyName}");
                }
            }
        }

        // 4. Pass execution forward to the query/command handler
        return await next();
    }
}
