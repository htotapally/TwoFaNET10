using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using TwoFaNET10.Models;
using TwoFaNET10.Services;

namespace TwoFaNET10.Extensions;

public static class PasskeyEndpoints
{
    public static IEndpointRouteBuilder MapPasskeyEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("api/passkey");

        group.MapPost("register-options", async (
            HttpContext context,
            IPasskeyService passkeyService,
            UserManager<ApplicationUser> userManager) =>
        {
            if (context.User.Identity is not { IsAuthenticated: true })
                return Results.Unauthorized();

            var user = await userManager.FindByNameAsync(context.User.Identity.Name!);
            if (user == null) return Results.BadRequest("User session profile not found.");

            var options = await passkeyService.GetAttestationOptionsAsync(user);
            context.Session.SetString("fido2.registerOptions", options.ToJson());

            return Results.Ok(options);
        });

        group.MapPost("register-credential", async (
            HttpContext context,
            [FromBody] Fido2NetLib.AuthenticatorAttestationRawResponse clientResponse,
            IPasskeyService passkeyService,
            UserManager<ApplicationUser> userManager) =>
        {
            if (context.User.Identity is not { IsAuthenticated: true })
                return Results.Unauthorized();

            var user = await userManager.FindByNameAsync(context.User.Identity.Name!);
            if (user == null) return Results.BadRequest("User not found.");

            var optionsJson = context.Session.GetString("fido2.registerOptions");
            if (string.IsNullOrEmpty(optionsJson))
                return Results.BadRequest("Passkey register tracking session expired. Please retry.");

            var result = await passkeyService.MakeCredentialAsync(
                clientResponse,
                user,
                friendlyName: $"{user.UserName}'s Device Key"
            );

            if (result.Success)
            {
                return Results.Ok(new { success = true, message = "Passkey securely committed to SQL Server!" });
            }

            return Results.BadRequest(result.Error);
        });

        return app;
    }
}
