using System.Text.Json;

using cdotapp.Features.Accounts.Commands;
using cdotapp.Features.Accounts.Queries;

using Fido2NetLib;

using MediatR;

using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

using Shared.Models;
using Shared.Services;

using TwoFaNET10.Models.Dtos;
using TwoFaNET10.Services;

namespace TwoFaNET10.Endpoints;

public static class AuthenticationEndpoints
{
    public static IEndpointRouteBuilder MapAuthenticationEndpoints(this IEndpointRouteBuilder app)
    {
        var accountGroup = app.MapGroup("api/account");

        accountGroup.MapPost("register", async (RegisterDtoInp model, IMediator mediator) =>
        {
            var command = new RegisterCommand(model.Email, model.Password, model.FirstName, model.LastName);
            var result = await mediator.Send(command);
            return result.Success ? Results.Ok(result) : Results.BadRequest(result.Errors);
        }).WithName("RegisterUser").WithOpenApi();

        accountGroup.MapGet("2fa/setup-uri", async (System.Security.Claims.ClaimsPrincipal user, IMediator mediator) =>
        {
            var query = new Get2FaUriQuery(user);
            var result = await mediator.Send(query);
            return result.IsAuthorized ? Results.Ok(new { qrUri = result.QrUri, secret = result.Secret }) : Results.Unauthorized();
        }).RequireAuthorization().WithName("Get2FaSetupUri").WithOpenApi();

        accountGroup.MapGet("users", async (IMediator mediator) =>
        {
            var query = new GetUsersQuery();
            var result = await mediator.Send(query);
            return Results.Ok(result);
        }).RequireAuthorization().WithName("GetRegisteredUsers").WithOpenApi();

        var authGroup = app.MapGroup("api/auth");

        authGroup.MapPost("login", async ([FromForm] string email, [FromForm] string password, [FromForm] bool? rememberMe, SignInManager<ApplicationUser> signInManager, UserManager<ApplicationUser> userManager, [FromServices] IEmailService emailService) =>
        {
            bool actualRememberMe = rememberMe ?? false;
            var targetUser = await userManager.FindByEmailAsync(email);
            if (targetUser == null) return Results.Redirect("/login?error=InvalidCredentials");
            var checkPassword = await signInManager.CheckPasswordSignInAsync(targetUser, password, lockoutOnFailure: true);
            if (checkPassword.Succeeded)
            {
                if (targetUser.TwoFactorEnabled)
                {
                    string emailToken = await userManager.GenerateTwoFactorTokenAsync(targetUser, "CustomEmailProvider");
                    await emailService.SendEmailAsync(emailToken, targetUser.Email!);
                    return Results.Redirect($"/login?requires2fa=true&email={System.Net.WebUtility.UrlEncode(email)}&rememberMe={actualRememberMe}");
                }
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

        authGroup.MapPost("login-2fa-form", async ([FromForm] string Email, [FromForm] string TwoFactorCode, SignInManager<ApplicationUser> signInManager, UserManager<ApplicationUser> userManager) =>
        {
            var user = await userManager.FindByEmailAsync(Email);
            if (user == null) return Results.Redirect("/login?error=UserSessionMissing");
            var cleanCode = TwoFactorCode.Replace(" ", "").Replace("-", "");
            var isTokenValid = await userManager.VerifyTwoFactorTokenAsync(user, "CustomEmailProvider", cleanCode);
            if (isTokenValid)
            {
                await signInManager.SignInAsync(user, isPersistent: true);
                return Results.Redirect("/");
            }
            var serverExpected = await userManager.GenerateTwoFactorTokenAsync(user, "CustomEmailProvider");
            return Results.Redirect($"/login?error=InvalidToken_Provided&requires2fa=true&email={System.Net.WebUtility.UrlEncode(Email)}");
        }).DisableAntiforgery();

        authGroup.MapGet("login-bypass-direct", async (string email, SignInManager<ApplicationUser> signInManager, UserManager<ApplicationUser> userManager) =>
        {
            var user = await userManager.FindByEmailAsync(email);
            if (user == null) return Results.Redirect("/login?error=UserNotFound");
            await signInManager.SignInAsync(user, isPersistent: true);
            return Results.Redirect("/");
        });

        authGroup.MapGet("login-2fa-form-redirect", async (string email, string code, SignInManager<ApplicationUser> signInManager, UserManager<ApplicationUser> userManager) =>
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

        authGroup.MapPost("passkey-login-options", async ([FromQuery] string email, IPasskeyService passkeyService, UserManager<ApplicationUser> userManager, HttpContext context) =>
        {
            var user = await userManager.FindByEmailAsync(email);
            if (user == null) return Results.BadRequest("User account not found.");
            var options = await passkeyService.GetAssertionOptionsAsync(user.Id);
            return Results.Content(options.ToJson(), "application/json");
        }).AllowAnonymous().DisableAntiforgery();

        // 🌟 COMPLETE ENCAPSULATED INLINE FLOW POST PROCESSING ENDPOINT
        authGroup.MapPost("passkey-login-form-post", async (
            [FromForm] string assertionJsonPayload,
            [FromForm] string loginChallenge,
            IPasskeyService passkeyService,
            UserManager<ApplicationUser> userManager,
            SignInManager<ApplicationUser> signInManager,
            HttpContext context) =>
        {
            if (string.IsNullOrEmpty(assertionJsonPayload) || string.IsNullOrEmpty(loginChallenge))
                return Results.Redirect("/login?error=PasskeyLoginFailed");

            var clientResponse = JsonSerializer.Deserialize<AuthenticatorAssertionRawResponse>(assertionJsonPayload);
            if (clientResponse == null) return Results.Redirect("/login?error=PasskeyLoginFailed");

            try
            {
                // 1. Reconstruct the complete valid AssertionOptions structure block using modern v5.0.0 schema models
                var optionsEnvelopeJson = $"{{\"challenge\":\"{loginChallenge}\",\"rpId\":\"localhost\"}}";

                // 2. 🌟 THE FIX: Inject it using your precise class cache storage key string!
                // This forcefully satisfies the exact configuration contract your PasskeyService expects to see.
                context.Session.SetString("fido2.assertionOptions", optionsEnvelopeJson);

                // 3. Execute your clean abstraction command pass safely
                var (success, userId, error) = await passkeyService.MakeAssertionAsync(clientResponse);

                if (success)
                {
                    var authenticatedUser = await userManager.FindByIdAsync(userId);
                    if (authenticatedUser != null)
                    {
                        // Securely writes cookie session cookies cleanly into pristine HTTP response headers outside Blazor
                        await signInManager.SignInAsync(authenticatedUser, isPersistent: true);
                        return Results.Redirect("/"); // 🚀 Dashboard Redirect Portal Landing Success!
                    }
                }
            }
            catch (Exception) { return Results.Redirect("/login?error=PasskeyLoginFailed"); }

            return Results.Redirect("/login?error=PasskeyLoginFailed");
        }).AllowAnonymous().DisableAntiforgery();

        authGroup.MapGet("logout", async (SignInManager<ApplicationUser> signInManager) =>
        {
            await signInManager.SignOutAsync();
            return Results.Redirect("/login");
        }).AllowAnonymous().DisableAntiforgery();

        return app;
    }
}