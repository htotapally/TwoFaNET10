using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using TwoFaNET10.Features.Accounts.Commands;
using TwoFaNET10.Features.Accounts.Queries;
using TwoFaNET10.Models.Dtos;

namespace TwoFaNET10.Extensions;

public static class AccountEndpoints
{
    public static IEndpointRouteBuilder MapAccountEndpoints(this IEndpointRouteBuilder app)
    {
        // 1. Group all account endpoints under a single route prefix
        var group = app.MapGroup("api/account");

        // 2. Modern Controller-less Register Endpoint
        group.MapPost("register", async (RegisterDtoInp model, IMediator mediator) =>
        {
            var command = new RegisterCommand(model.Email, model.Password, model.FirstName, model.LastName);
            var result = await mediator.Send(command);

            return result.Success
                ? Results.Ok(result)
                : Results.BadRequest(result.Errors);
        })
        .WithName("RegisterUser")
        .WithOpenApi(); // Keeps Swagger integration intact!

        // 3. Modern Controller-less 2FA Setup URI Endpoint
        group.MapGet("2fa/setup-uri", async (System.Security.Claims.ClaimsPrincipal user, IMediator mediator) =>
        {
            var query = new Get2FaUriQuery(user);
            var result = await mediator.Send(query);

            return result.IsAuthorized
                ? Results.Ok(new { qrUri = result.QrUri, secret = result.Secret })
                : Results.Unauthorized();
        })
        .RequireAuthorization() // 👈 Replaces the old [Authorize] controller attribute
        .WithName("Get2FaSetupUri")
        .WithOpenApi();

        // Inside Extensions/AccountEndpoints.cs -> MapAccountEndpoints()

        // 🌟 Exposed endpoint: GET /api/account/users
        group.MapGet("users", async (IMediator mediator) =>
        {
            var query = new GetUsersQuery();
            var result = await mediator.Send(query);

            return Results.Ok(result);
        })
        .RequireAuthorization() // Restricts data access strictly to authenticated sessions
        .WithName("GetRegisteredUsers")
        .WithOpenApi();

        return app;
    }


}
