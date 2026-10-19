using Microsoft.AspNetCore.Mvc;

using Shared.Services.Api;

namespace cdotweb.Endpoints;

public static class UserEndpoints
{
    public static void MapUserEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/users")
                       .AddEndpointFilterFactory((context, next) =>
                           cdotweb.Infrastructure.Security.EndpointPolicyFilter.CreateFactory(context, next));

        group.MapGet("/", async ([FromServices] IUserService userService) =>
        {
            var users = await userService.GetRegisteredUsersAsync();
            return Results.Ok(users);
        })
        .RequireAuthorization("CanViewUsers") // 🔐 Native security evaluation replaces the custom attribute perfectly!
        .WithName("GetAllUsersAdminListApi")
        .WithSummary("Retrieves all registered user profiles")
        .WithDescription("Pulls clean employee data records straight out of the decoupled ApplicationDbContext.");
    }
}
