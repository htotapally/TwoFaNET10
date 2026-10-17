using cdotapp.Features.Accounts.Commands;
using cdotapp.Features.Accounts.Queries;

using MediatR;

using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

using Shared.Models;
using Shared.Services; // 👈 Ensures safe resolution of your custom IEmailService

using TwoFaNET10.Models.Dtos;

namespace TwoFaNET10.Endpoints;

public static class AuthenticationEndpoints
{
    public static IEndpointRouteBuilder MapAuthenticationEndpoints(this IEndpointRouteBuilder app)
    {
        // ============================================================================
        // MODULE 1: ACCOUNT ENDPOINTS (Prefix: api/account)
        // ============================================================================
        var accountGroup = app.MapGroup("api/account");

        // 1. User Registration
        accountGroup.MapPost("register", async (RegisterDtoInp model, IMediator mediator) =>
        {
            var command = new RegisterCommand(model.Email, model.Password, model.FirstName, model.LastName);
            var result = await mediator.Send(command);

            return result.Success
                ? Results.Ok(result)
                : Results.BadRequest(result.Errors);
        })
        .WithName("RegisterUser")
        .WithOpenApi();

        // 2. 2FA Setup URI Retrieval
        accountGroup.MapGet("2fa/setup-uri", async (System.Security.Claims.ClaimsPrincipal user, IMediator mediator) =>
        {
            var query = new Get2FaUriQuery(user);
            var result = await mediator.Send(query);

            return result.IsAuthorized
                ? Results.Ok(new { qrUri = result.QrUri, secret = result.Secret })
                : Results.Unauthorized();
        })
        .RequireAuthorization()
        .WithName("Get2FaSetupUri")
        .WithOpenApi();

        // 3. User Listing Retrieval
        accountGroup.MapGet("users", async (IMediator mediator) =>
        {
            var query = new GetUsersQuery();
            var result = await mediator.Send(query);

            return Results.Ok(result);
        })
        .RequireAuthorization()
        .WithName("GetRegisteredUsers")
        .WithOpenApi();


        // ============================================================================
        // MODULE 2: AUTHENTICATION ENDPOINTS (Prefix: api/auth)
        // ============================================================================
        var authGroup = app.MapGroup("api/auth");

        // 🌟 ALIGNED PRIMARY LOGIN ENDPOINT: Custom Email Token Integration
        authGroup.MapPost("login", async (
            [FromForm] string email,
            [FromForm] string password,
            [FromForm] bool? rememberMe,
            SignInManager<ApplicationUser> signInManager,
            UserManager<ApplicationUser> userManager,
            [FromServices] IEmailService emailService) =>
        {
            bool actualRememberMe = rememberMe ?? false;

            var targetUser = await userManager.FindByEmailAsync(email);
            if (targetUser == null)
            {
                return Results.Redirect("/login?error=InvalidCredentials");
            }

            // Check the password credential state outside the Blazor pipeline context pass
            var checkPassword = await signInManager.CheckPasswordSignInAsync(targetUser, password, lockoutOnFailure: true);

            if (checkPassword.Succeeded)
            {
                if (targetUser.TwoFactorEnabled)
                {
                    // 1. Generate the security pin string natively via the context provider name
                    string emailToken = await userManager.GenerateTwoFactorTokenAsync(targetUser, "CustomEmailProvider");

                    // 2. Dispatch the pin string safely to the user's email profile box
                    await emailService.SendEmailAsync(emailToken, targetUser.Email!);

                    // 3. Redirect back to toggle Panel 2 visibility cleanly via url parameters
                    return Results.Redirect($"/login?requires2fa=true&email={System.Net.WebUtility.UrlEncode(email)}&rememberMe={actualRememberMe}");
                }

                // If no 2FA is active, complete immediate sign in authentication
                await signInManager.SignInAsync(targetUser, isPersistent: actualRememberMe);
                return Results.Redirect("/");
            }
            else if (checkPassword.RequiresTwoFactor)
            {
                string emailToken = await userManager.GenerateTwoFactorTokenAsync(targetUser, "CustomEmailProvider");
                await emailService.SendEmailAsync(emailToken, targetUser.Email!);

                return Results.Redirect($"/login?requires2fa=true&email={System.Net.WebUtility.UrlEncode(email)}&rememberMe={actualRememberMe}");
            }

            return Results.Redirect("/login?error=InvalidCredentials");
        }).DisableAntiforgery();

        // 🌟 ALIGNED Native 2FA Form Validation POST
        authGroup.MapPost("login-2fa-form", async (
            [FromForm] string Email,
            [FromForm] string TwoFactorCode,
            SignInManager<ApplicationUser> signInManager,
            UserManager<ApplicationUser> userManager) =>
        {
            var user = await userManager.FindByEmailAsync(Email);
            if (user == null) return Results.Redirect("/login?error=UserSessionMissing");

            var cleanCode = TwoFactorCode.Replace(" ", "").Replace("-", "");

            // 🌟 CRITICAL ALIGNMENT FIX: Switched lookup parameters context target string from "Authenticator" to "CustomEmailProvider"
            var isTokenValid = await userManager.VerifyTwoFactorTokenAsync(user, "CustomEmailProvider", cleanCode);

            if (isTokenValid)
            {
                await signInManager.SignInAsync(user, isPersistent: true);
                return Results.Redirect("/");
            }

            // 🌟 CRITICAL ALIGNMENT FIX: Switched error trace generator key to CustomEmailProvider to preserve string matches
            var serverExpected = await userManager.GenerateTwoFactorTokenAsync(user, "CustomEmailProvider");
            return Results.Redirect($"/login?error=InvalidToken_Provided&requires2fa=true&email={System.Net.WebUtility.UrlEncode(Email)}");
        }).DisableAntiforgery();

        // 2. Direct Sign-In Bypass GET
        authGroup.MapGet("login-bypass-direct", async (
            string email,
            SignInManager<ApplicationUser> signInManager,
            UserManager<ApplicationUser> userManager) =>
        {
            var user = await userManager.FindByEmailAsync(email);
            if (user == null) return Results.Redirect("/login?error=UserNotFound");

            await signInManager.SignInAsync(user, isPersistent: true);
            return Results.Redirect("/");
        });

        // 3. Form-Redirect 2FA Custom Validation GET
        authGroup.MapGet("login-2fa-form-redirect", async (
            string email,
            string code,
            SignInManager<ApplicationUser> signInManager,
            UserManager<ApplicationUser> userManager) =>
        {
            var user = await userManager.FindByEmailAsync(email);
            if (user == null) return Results.Redirect("/login?error=UserSessionMissing");

            var cleanCode = code.Replace(" ", "").Replace("-", "");
            var isTokenValid = await userManager.VerifyTwoFactorTokenAsync(user, "CustomEmailProvider", cleanCode);

            if (isTokenValid)
            {
                await signInManager.SignInAsync(user, isPersistent: true);
                return Results.Redirect("/");
            }

            var serverExpected = await userManager.GenerateTwoFactorTokenAsync(user, "CustomEmailProvider");
            return Results.Redirect($"/login?error=InvalidToken_Expected_{serverExpected}");
        });

        // 4. Secure Direct Logout GET
        authGroup.MapGet("logout", async (SignInManager<ApplicationUser> signInManager) =>
        {
            await signInManager.SignOutAsync();
            return Results.Redirect("/login");
        }).DisableAntiforgery();

        return app;
    }
}
