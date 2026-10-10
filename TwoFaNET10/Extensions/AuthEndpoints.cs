using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using TwoFaNET10.Models;

namespace TwoFaNET10.Extensions;

public static class AuthEndpoints
{
    public static IEndpointRouteBuilder MapAuthEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("api/auth");

        // Endpoint B: Validates native form submissions for users with 2FA active
        group.MapPost("login-2fa-form", async (
            [FromForm] string Email,
            [FromForm] string TwoFactorCode,
            SignInManager<ApplicationUser> signInManager,
            UserManager<ApplicationUser> userManager) =>
        {
            var user = await userManager.FindByEmailAsync(Email);
            if (user == null) return Results.Redirect("/login?error=UserSessionMissing");

            var cleanCode = TwoFactorCode.Replace(" ", "").Replace("-", "");
            var isTokenValid = await userManager.VerifyTwoFactorTokenAsync(user, "Authenticator", cleanCode);

            if (isTokenValid)
            {
                await signInManager.SignInAsync(user, isPersistent: true);
                return Results.Redirect("/");
            }

            var serverExpected = await userManager.GenerateTwoFactorTokenAsync(user, "Authenticator");
            return Results.Redirect($"/login?error=InvalidToken_Expected_{serverExpected}");
        });

        // Endpoint A: Handles direct sign-in for users with 2FA active
        group.MapGet("login-bypass-direct", async (
            string email,
            SignInManager<ApplicationUser> signInManager,
            UserManager<ApplicationUser> userManager) =>
        {
            var user = await userManager.FindByEmailAsync(email);
            if (user == null) return Results.Redirect("/login?error=UserNotFound");

            await signInManager.SignInAsync(user, isPersistent: true);
            return Results.Redirect("/");
        });

        // Inside AuthEndpoints.cs

        group.MapGet("login-2fa-form-redirect", async (
            string email,
            string code,
            SignInManager<ApplicationUser> signInManager,
            UserManager<ApplicationUser> userManager) =>
        {
            var user = await userManager.FindByEmailAsync(email);
            if (user == null) return Results.Redirect("/login?error=UserSessionMissing");

            var cleanCode = code.Replace(" ", "").Replace("-", "");

            // 1. 🌟 CRITICAL ALIGNMENT FIX: Change "Authenticator" to your custom injected string key context name
            var isTokenValid = await userManager.VerifyTwoFactorTokenAsync(user, "CustomEmailProvider", cleanCode);

            if (isTokenValid)
            {
                await signInManager.SignInAsync(user, isPersistent: true);
                return Results.Redirect("/"); // Instant dashboard workspace access!
            }

            // 2. 🌟 CRITICAL ALIGNMENT FIX: Also change this generation tracker key to CustomEmailProvider to print errors correctly
            var serverExpected = await userManager.GenerateTwoFactorTokenAsync(user, "CustomEmailProvider");
            return Results.Redirect($"/login?error=InvalidToken_Expected_{serverExpected}");
        });

        /*
        // Endpoint B: Validates 2FA submissions entirely outside of the WebSockets layer
        group.MapGet("login-2fa-form-redirect", async (
            string email,
            string code,
            SignInManager<ApplicationUser> signInManager,
            UserManager<ApplicationUser> userManager) =>
        {
            var user = await userManager.FindByEmailAsync(email);
            if (user == null) return Results.Redirect("/login?error=UserSessionMissing");

            var cleanCode = code.Replace(" ", "").Replace("-", "");
            var isTokenValid = await userManager.VerifyTwoFactorTokenAsync(user, "Authenticator", cleanCode);

            if (isTokenValid)
            {
                await signInManager.SignInAsync(user, isPersistent: true);
                return Results.Redirect("/");
            }

            var serverExpected = await userManager.GenerateTwoFactorTokenAsync(user, "Authenticator");
            return Results.Redirect($"/login?error=InvalidToken_Expected_{serverExpected}");
        });

        // SECURE LOGOUT HTTP ENDPOINT
        group.MapGet("logout-direct", async (SignInManager<ApplicationUser> signInManager) =>
        {
            await signInManager.SignOutAsync();
            return Results.Redirect("/login");
        });
        */

        return app;
    }
    
}
