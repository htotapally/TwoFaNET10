namespace cdotweb.Endpoints;

using cdotapp.Features.Accounts.Queries;

using MediatR;

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

using Shared.Models;

public static class UserEndpoints
{
    public static void MapUserEndpoints(this IEndpointRouteBuilder app)
    {
        // FORCE FULL QUALIFICATION: Stops the compiler from treating this as an IO File Operation
        var group = app.MapGroup("/api/users")
                       .AddEndpointFilterFactory((context, next) =>
                           cdotweb.Infrastructure.Security.EndpointPolicyFilter.CreateFactory(context, next));

        group.MapGet("/", [AuthorizePolicy("CanViewUsers")] async (ISender mediator) =>
        {
            var users = await mediator.Send(new GetUsersQuery());
            return Results.Ok(users);
        });
    }
}
